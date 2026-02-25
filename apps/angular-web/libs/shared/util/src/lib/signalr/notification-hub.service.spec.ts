import { TestBed } from '@angular/core/testing';
import { MsalService } from '@azure/msal-angular';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { Environment } from '../environment/environment.model';
import { ENVIRONMENT } from '../environment/environment.token';
import { AppInsightsService } from '../telemetry/app-insights.service';
import { NotificationHubService } from './notification-hub.service';

const environment: Environment = {
  production: false,
  defaultLocale: 'en',
  api: { primary: { baseUrl: 'https://localhost:5001/api', name: 'Primary' } },
  notificationHub: { hubUrl: 'http://localhost:7072/api', trustedOrigins: ['http://localhost:7072'] },
};

function setup(overrides: Partial<Environment> = {}): NotificationHubService {
  const account = { username: 'test@adventureworks.com', localAccountId: 'object-id-1' };

  TestBed.configureTestingModule({
    providers: [
      { provide: ENVIRONMENT, useValue: { ...environment, ...overrides } },
      { provide: AppInsightsService, useValue: { trackException: vi.fn() } },
      { provide: MsalService, useValue: { instance: { getActiveAccount: () => account } } },
    ],
  });

  return TestBed.inject(NotificationHubService);
}

describe('NotificationHubService', () => {
  const start = vi.fn(async () => undefined);
  let withUrl: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    start.mockClear();
    withUrl = vi.spyOn(HubConnectionBuilder.prototype, 'withUrl');
    vi.spyOn(HubConnectionBuilder.prototype, 'build').mockReturnValue({
      start,
      onreconnecting: vi.fn(),
      onreconnected: vi.fn(),
      onclose: vi.fn(),
    } as unknown as HubConnection);
  });

  afterEach(() => vi.restoreAllMocks());

  it('connects to the notification hub and says which user is negotiating', async () => {
    const service = setup();

    await service.connect();

    expect(withUrl).toHaveBeenCalledWith(
      'http://localhost:7072/api',
      expect.objectContaining({ headers: { 'x-notification-user-id': 'object-id-1' } }),
    );
    expect(service.connectionStatus()).toBe('connected');
  });

  it.each([
    ['is missing', undefined],
    ['was deployed blank', { hubUrl: '', trustedOrigins: [''] }],
  ])('stays disconnected where the notification hub %s', async (_case, notificationHub) => {
    const service = setup({ notificationHub });

    await service.connect();

    expect(start).not.toHaveBeenCalled();
    expect(service.connectionStatus()).toBe('disconnected');
    expect(TestBed.inject(AppInsightsService).trackException).not.toHaveBeenCalled();
  });
});
