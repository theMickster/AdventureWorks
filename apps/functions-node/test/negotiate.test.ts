import { HttpRequest, InvocationContext, type HttpResponseInit } from '@azure/functions';
import { afterAll, beforeAll, describe, expect, it, vi } from 'vitest';
import { connectionInfoInput, createNegotiateHandler, USER_ID_HEADER } from '../src/negotiate.js';
import { signalROutput } from '../src/notifications.js';
import { createTokens, type Tokens } from './tokens.js';

const connectionInfo = { url: 'https://signalr.example.com/client/', accessToken: 'service-token' };
let tokens: Tokens;

beforeAll(async () => {
  tokens = await createTokens();
});

afterAll(() => vi.unstubAllEnvs());

async function negotiate({ roles = [] as string[], userId = 'user-1', headers = {} as Record<string, string> } = {}) {
  const request = new HttpRequest({
    method: 'POST',
    url: 'http://localhost/api/negotiate',
    headers: { authorization: `Bearer ${await tokens.sign({ roles })}`, [USER_ID_HEADER]: userId, ...headers },
  });
  const context = new InvocationContext({ logHandler: vi.fn() });
  context.extraInputs.set(connectionInfoInput, connectionInfo);

  const response = (await createNegotiateHandler(tokens.keys)(request, context)) as HttpResponseInit;

  return { response, groupActions: context.extraOutputs.get(signalROutput) };
}

const action = (groupName: string, type: 'add' | 'remove') => ({ userId: 'user-1', groupName, action: type });

describe('negotiate', () => {
  it('returns the connection and joins only the teams the user has a role for', async () => {
    const { response, groupActions } = await negotiate({ roles: ['Buyer'] });

    expect(response).toMatchObject({ status: 200, jsonBody: connectionInfo });
    expect(groupActions).toEqual([
      action('sales-team', 'remove'),
      action('purchasing-team', 'add'),
      action('hr-team', 'remove'),
      action('production-team', 'remove'),
    ]);
  });

  it('removes a user with no roles from every team', async () => {
    const { response, groupActions } = await negotiate();

    expect(response.status).toBe(200);
    expect(groupActions).toEqual(
      ['sales-team', 'purchasing-team', 'hr-team', 'production-team'].map((group) => action(group, 'remove')),
    );
  });

  it('joins an Admin to every team', async () => {
    const { groupActions } = await negotiate({ roles: ['Admin'] });

    expect(groupActions).toEqual(
      ['sales-team', 'purchasing-team', 'hr-team', 'production-team'].map((group) => action(group, 'add')),
    );
  });

  it("refuses to hand out another user's connection", async () => {
    const { response, groupActions } = await negotiate({ userId: 'user-2', roles: ['HR'] });

    expect(response.status).toBe(403);
    expect(response.jsonBody).not.toHaveProperty('accessToken');
    expect(groupActions).toBeUndefined();
  });

  it('returns no connection and changes no groups without a valid token', async () => {
    const { response, groupActions } = await negotiate({ headers: { authorization: 'Bearer forged' } });

    expect(response.status).toBe(401);
    expect(response.jsonBody).not.toHaveProperty('accessToken');
    expect(groupActions).toBeUndefined();
  });

  it('echoes a valid correlation ID', async () => {
    const { response } = await negotiate({ headers: { 'x-correlation-id': 'abc-123' } });

    expect(response.headers).toEqual({ 'X-Correlation-Id': 'abc-123' });
  });

  it('replaces an unusable correlation ID on a refused request', async () => {
    const { response } = await negotiate({ userId: 'user-2', headers: { 'x-correlation-id': 'a b<c>' } });

    expect(response.headers).toEqual({ 'X-Correlation-Id': expect.stringMatching(/^[0-9a-f-]{36}$/) });
  });
});
