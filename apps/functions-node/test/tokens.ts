import { createLocalJWKSet, exportJWK, generateKeyPair, SignJWT, type JWTPayload, type JWTVerifyGetKey } from 'jose';
import { vi } from 'vitest';

export const TENANT_ID = 'tenant-1';

export interface Tokens {
  keys: JWTVerifyGetKey;
  /** Signs a valid token for `user-1`; `claims` overrides any part of it. */
  sign: (claims?: JWTPayload) => Promise<string>;
}

/** Stubs the Entra settings and creates real signed tokens that match them. */
export async function createTokens(): Promise<Tokens> {
  vi.stubEnv('EntraTenantId', TENANT_ID);
  vi.stubEnv('EntraClientId', 'client-1');
  vi.stubEnv('EntraRequiredScope', 'access');

  const { publicKey, privateKey } = await generateKeyPair('RS256');

  return {
    keys: createLocalJWKSet({ keys: [await exportJWK(publicKey)] }),
    sign: (claims = {}) =>
      new SignJWT({
        iss: `https://login.microsoftonline.com/${TENANT_ID}/v2.0`,
        aud: 'client-1',
        exp: Math.floor(Date.now() / 1000) + 600,
        oid: 'user-1',
        scp: 'access',
        ...claims,
      })
        .setProtectedHeader({ alg: 'RS256' })
        .sign(privateKey),
  };
}
