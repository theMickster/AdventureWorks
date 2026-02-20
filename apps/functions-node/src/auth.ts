import { createRemoteJWKSet, errors, jwtVerify, type JWTPayload, type JWTVerifyGetKey } from 'jose';

/** A request the caller is not allowed to make. Any other error from `authenticate` is a server fault. */
export class AuthError extends Error {
  constructor(
    readonly status: 401 | 403,
    message: string,
  ) {
    super(message);
  }
}

export interface Principal {
  /** Entra object ID (`oid`). */
  userId: string;
  roles: string[];
}

/** Failures caused by the token itself, as opposed to failing to fetch Entra's signing keys. */
const INVALID_TOKEN_ERRORS = [
  errors.JWTExpired,
  errors.JWTClaimValidationFailed,
  errors.JWTInvalid,
  errors.JWSInvalid,
  errors.JWSSignatureVerificationFailed,
  errors.JOSEAlgNotAllowed,
  errors.JOSENotSupported,
  errors.JWKSNoMatchingKey,
];

let entraKeys: JWTVerifyGetKey | undefined;

function setting(name: string): string {
  const value = process.env[name];
  if (!value) {
    throw new Error(`The ${name} app setting is missing.`);
  }

  return value;
}

/**
 * Verifies the Entra access token in an `Authorization` header.
 * @param keys Signing key source. Defaults to the tenant's published keys.
 */
export async function authenticate(authorization: string | null, keys?: JWTVerifyGetKey): Promise<Principal> {
  const tenantId = setting('EntraTenantId');
  const clientId = setting('EntraClientId');
  const requiredScope = setting('EntraRequiredScope');

  const token = /^Bearer (\S+)$/i.exec(authorization ?? '')?.[1];
  if (!token) {
    throw new AuthError(401, 'A bearer token is required.');
  }

  entraKeys ??= createRemoteJWKSet(new URL(`https://login.microsoftonline.com/${tenantId}/discovery/v2.0/keys`));

  let payload: JWTPayload;
  try {
    ({ payload } = await jwtVerify(token, keys ?? entraKeys, {
      algorithms: ['RS256'],
      // Entra issues v1.0 or v2.0 tokens depending on the API app registration.
      issuer: [`https://sts.windows.net/${tenantId}/`, `https://login.microsoftonline.com/${tenantId}/v2.0`],
      audience: [clientId, `api://${clientId}`],
      requiredClaims: ['exp', 'oid'],
    }));
  } catch (error: unknown) {
    if (INVALID_TOKEN_ERRORS.some((type) => error instanceof type)) {
      throw new AuthError(401, 'The bearer token is not valid.');
    }
    throw error;
  }

  const { oid, scp, roles } = payload;
  if (typeof oid !== 'string' || !oid) {
    throw new AuthError(401, 'The bearer token is not valid.');
  }
  if (typeof scp !== 'string' || !scp.split(' ').includes(requiredScope)) {
    throw new AuthError(403, 'The bearer token does not grant the required scope.');
  }

  return { userId: oid, roles: Array.isArray(roles) ? roles.filter((role) => typeof role === 'string') : [] };
}
