import { createLocalJWKSet, errors, exportJWK, generateKeyPair, SignJWT, type JWTPayload } from 'jose';
import { afterAll, beforeAll, describe, expect, it, vi } from 'vitest';
import { authenticate, AuthError } from '../src/auth.js';
import { createTokens, TENANT_ID, type Tokens } from './tokens.js';

let tokens: Tokens;

beforeAll(async () => {
  tokens = await createTokens();
});

afterAll(() => vi.unstubAllEnvs());

const verify = (token: string) => authenticate(`Bearer ${token}`, tokens.keys);

describe('authenticate', () => {
  it('returns the object ID and app roles from a v2.0 token', async () => {
    const token = await tokens.sign({ roles: ['HR'] });

    await expect(verify(token)).resolves.toEqual({ userId: 'user-1', roles: ['HR'] });
  });

  it('accepts a v1.0 token with no app roles', async () => {
    const token = await tokens.sign({ iss: `https://sts.windows.net/${TENANT_ID}/`, aud: 'api://client-1' });

    await expect(verify(token)).resolves.toEqual({ userId: 'user-1', roles: [] });
  });

  it.each<[string, JWTPayload]>([
    ['expired', { exp: Math.floor(Date.now() / 1000) - 60 }],
    ['for another audience', { aud: 'another-api' }],
    ['from another tenant', { iss: 'https://login.microsoftonline.com/another-tenant/v2.0' }],
    ['without an object ID', { oid: undefined }],
  ])('rejects a token that is %s with 401', async (_, claims) => {
    await expect(verify(await tokens.sign(claims))).rejects.toMatchObject({ status: 401 });
  });

  it('rejects a token signed with another key with 401', async () => {
    const other = await generateKeyPair('RS256');
    const keys = createLocalJWKSet({ keys: [await exportJWK(other.publicKey)] });

    await expect(authenticate(`Bearer ${await tokens.sign()}`, keys)).rejects.toMatchObject({ status: 401 });
  });

  it('rejects a token signed with an algorithm other than RS256 with 401', async () => {
    const token = await new SignJWT({ oid: 'user-1' })
      .setProtectedHeader({ alg: 'HS256' })
      .sign(new TextEncoder().encode('a-shared-secret-that-is-long-enough'));

    await expect(verify(token)).rejects.toMatchObject({ status: 401 });
  });

  it.each([null, '', 'Basic abc', 'Bearer not-a-token'])('rejects the header %j with 401', async (header) => {
    await expect(authenticate(header, tokens.keys)).rejects.toMatchObject({ status: 401 });
  });

  it('rejects a token without the required scope with 403', async () => {
    await expect(verify(await tokens.sign({ scp: 'User.Read' }))).rejects.toMatchObject({ status: 403 });
  });

  it('does not blame the caller when the signing keys cannot be fetched', async () => {
    const unreachable = () => Promise.reject(new errors.JWKSTimeout());

    const result = authenticate(`Bearer ${await tokens.sign()}`, unreachable);

    await expect(result).rejects.not.toBeInstanceOf(AuthError);
  });

  it('refuses to run when a setting is missing', async () => {
    vi.stubEnv('EntraClientId', '');

    await expect(verify(await tokens.sign())).rejects.toThrow('EntraClientId');
  });
});
