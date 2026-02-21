import type { InvocationContext } from '@azure/functions';
import appInsights from 'applicationinsights';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CLOUD_ROLE_NAME, logTrace, startTelemetry, trackMetric } from '../src/telemetry.js';

vi.mock('applicationinsights', () => ({ default: { setup: vi.fn(), defaultClient: undefined } }));

const sdk = appInsights as unknown as { setup: ReturnType<typeof vi.fn>; defaultClient: unknown };
const start = vi.fn();

beforeEach(() => {
  sdk.setup.mockReturnValue({ start });
  vi.stubEnv('OTEL_SERVICE_NAME', undefined);
});

afterEach(() => {
  sdk.defaultClient = undefined;
  vi.unstubAllEnvs();
  vi.resetAllMocks();
});

describe('startTelemetry', () => {
  it.each([undefined, ''])('does not start the SDK when the connection string is %j', (connectionString) => {
    vi.stubEnv('APPLICATIONINSIGHTS_CONNECTION_STRING', connectionString);

    startTelemetry();

    expect(sdk.setup).not.toHaveBeenCalled();
    expect(process.env.OTEL_SERVICE_NAME).toBeUndefined();
  });

  it('sets the cloud role name before the SDK starts', () => {
    vi.stubEnv('APPLICATIONINSIGHTS_CONNECTION_STRING', 'InstrumentationKey=test');
    let roleNameAtSetup: string | undefined;
    sdk.setup.mockImplementation(() => {
      roleNameAtSetup = process.env.OTEL_SERVICE_NAME;
      return { start };
    });

    startTelemetry();

    expect(roleNameAtSetup).toBe(CLOUD_ROLE_NAME);
    expect(start).toHaveBeenCalledOnce();
  });
});

describe('logTrace', () => {
  const properties = { correlationId: 'abc-123', eventType: 'InventoryLow' };

  it('writes only to the SDK when it is running', () => {
    const trackTrace = vi.fn();
    sdk.defaultClient = { trackTrace };
    const log = vi.fn();

    logTrace({ log } as unknown as InvocationContext, 'message', properties);

    expect(trackTrace).toHaveBeenCalledExactlyOnceWith({
      message: 'message',
      properties,
      severity: 'Information',
    });
    expect(log).not.toHaveBeenCalled();
  });

  it('writes to the invocation log when the SDK is not running', () => {
    const log = vi.fn();

    logTrace({ log } as unknown as InvocationContext, 'message', properties);

    expect(log).toHaveBeenCalledExactlyOnceWith('message', properties);
  });
});

describe('trackMetric', () => {
  const properties = { correlationId: 'abc-123', eventType: 'InventoryLow' };

  it('writes only to the SDK when it is running', () => {
    const sdkTrackMetric = vi.fn();
    sdk.defaultClient = { trackMetric: sdkTrackMetric };
    const log = vi.fn();

    trackMetric({ log } as unknown as InvocationContext, 'notification.dlq.depth', 5, properties);

    expect(sdkTrackMetric).toHaveBeenCalledExactlyOnceWith({ name: 'notification.dlq.depth', value: 5, properties });
    expect(log).not.toHaveBeenCalled();
  });

  it('writes to the invocation log when the SDK is not running', () => {
    const log = vi.fn();

    trackMetric({ log } as unknown as InvocationContext, 'notification.dlq.depth', 5, properties);

    expect(log).toHaveBeenCalledExactlyOnceWith('notification.dlq.depth=5', properties);
  });
});
