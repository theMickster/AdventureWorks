import { randomUUID } from 'node:crypto';
import { app, input, type HttpHandler, type InvocationContext } from '@azure/functions';
import type { JWTVerifyGetKey } from 'jose';
import { authenticate, AuthError, type Principal } from './auth.js';
import { HUB_NAME, signalROutput } from './notifications.js';
import { logTrace } from './telemetry.js';
import { ADMIN_ROLE, TEAM_GROUPS } from './teams.js';

/**
 * The connection binding can only read the user ID from the request, and it runs before the handler. The handler
 * therefore returns the connection only when this header matches the verified token.
 */
export const USER_ID_HEADER = 'x-notification-user-id';

const CORRELATION_ID_PATTERN = /^[\w-]{1,128}$/;

export const connectionInfoInput = input.generic({
  type: 'signalRConnectionInfo',
  name: 'connectionInfo',
  hubName: HUB_NAME,
  connectionStringSetting: 'AzureSignalRConnectionString',
  userId: `{headers.${USER_ID_HEADER}}`,
});

function trace(context: InvocationContext, message: string, correlationId: string): void {
  logTrace(context, message, { correlationId, eventType: 'Negotiate' });
}

/**
 * Builds the handler that signs a user in to the notification hub and sets their team groups from their app roles.
 * @param keys Signing key source. Defaults to the tenant's published keys.
 */
export function createNegotiateHandler(keys?: JWTVerifyGetKey): HttpHandler {
  return async (request, context) => {
    const incoming = request.headers.get('x-correlation-id');
    const correlationId = incoming && CORRELATION_ID_PATTERN.test(incoming) ? incoming : randomUUID();
    const headers = { 'X-Correlation-Id': correlationId };
    const reject = (status: number, message: string) => {
      trace(context, `Negotiate refused with ${status}: ${message}`, correlationId);
      return { status, headers, jsonBody: { message } };
    };

    let principal: Principal;
    try {
      principal = await authenticate(request.headers.get('authorization'), keys);
    } catch (error: unknown) {
      if (error instanceof AuthError) {
        return reject(error.status, error.message);
      }
      context.error(`Negotiate failed. correlationId=${correlationId}`, error);
      return { status: 500, headers, jsonBody: { message: 'The request could not be processed.' } };
    }

    const { userId, roles } = principal;
    if (request.headers.get(USER_ID_HEADER) !== userId) {
      return reject(403, `The ${USER_ID_HEADER} header does not match the signed-in user.`);
    }

    // Membership belongs to the user and outlives a connection, so teams the user no longer has are removed.
    context.extraOutputs.set(
      signalROutput,
      Object.entries(TEAM_GROUPS).map(([role, groupName]) => ({
        userId,
        groupName,
        action: roles.includes(role) || roles.includes(ADMIN_ROLE) ? 'add' : 'remove',
      })),
    );
    trace(context, 'Negotiate succeeded.', correlationId);

    return { status: 200, headers, jsonBody: context.extraInputs.get(connectionInfoInput) };
  };
}

export function registerNegotiateFunction(): void {
  app.http('negotiate', {
    methods: ['POST'],
    // The Entra bearer token is the credential, so no function key is required.
    authLevel: 'anonymous',
    extraInputs: [connectionInfoInput],
    extraOutputs: [signalROutput],
    handler: createNegotiateHandler(),
  });
}
