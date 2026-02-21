import { computed, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { InteractionStatus, RedirectRequest } from '@azure/msal-browser';
import { MSAL_GUARD_CONFIG, MsalBroadcastService, MsalGuardConfiguration, MsalService } from '@azure/msal-angular';
import { filter } from 'rxjs';
import { AuthUser } from './auth.model';
import { NotificationService } from '../notification/notification.service';
import { NotificationHubService } from '../signalr/notification-hub.service';
import { SignalrService } from '../signalr/signalr.service';
import { AppInsightsService } from '../telemetry/app-insights.service';

/** Signal-based wrapper around MSAL services for authentication state management. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly msalService = inject(MsalService);
  private readonly msalBroadcastService = inject(MsalBroadcastService);
  private readonly guardConfig = inject<MsalGuardConfiguration>(MSAL_GUARD_CONFIG);
  private readonly signalrService = inject(SignalrService);
  private readonly notificationHubService = inject(NotificationHubService);
  private readonly notificationService = inject(NotificationService);
  private readonly appInsightsService = inject(AppInsightsService);
  private logoutExecution: Promise<void> | null = null;

  readonly isAuthenticated = signal(false);
  readonly user = signal<AuthUser | null>(null);

  readonly displayName = computed(() => this.user()?.name ?? '');
  readonly userInitials = computed(() => {
    const name = this.user()?.name;
    if (!name) return '';
    const parts = name.trim().split(/\s+/);
    const first = parts[0]?.[0] ?? '';
    const last = parts.length > 1 ? parts[parts.length - 1][0] : '';
    return (first + last).toUpperCase();
  });

  constructor() {
    this.msalBroadcastService.inProgress$
      .pipe(
        filter((status) => status === InteractionStatus.None),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.checkAndSetActiveAccount();
        this.updateAuthState();
      });
  }

  /** Call once at app startup to handle redirect responses. */
  initialize(): void {
    this.msalService.handleRedirectObservable().subscribe();
  }

  /** Trigger a redirect login flow. */
  login(): void {
    const authRequest = this.guardConfig.authRequest;
    this.msalService.loginRedirect({ ...authRequest } as RedirectRequest).subscribe();
  }

  /** Trigger a redirect logout flow. Disconnects both SignalR hubs and clears notifications before redirecting. */
  logout(): void {
    if (this.logoutExecution) {
      return;
    }

    this.logoutExecution = (async () => {
      const disconnects = await Promise.allSettled([
        this.signalrService.disconnect(),
        this.notificationHubService.disconnect(),
      ]);
      for (const result of disconnects) {
        if (result.status === 'rejected') {
          const error: unknown = result.reason;
          this.appInsightsService.trackException(error instanceof Error ? error : new Error(String(error)));
        }
      }

      this.notificationService.reset();
      this.logoutExecution = null;
      this.msalService.logoutRedirect({ postLogoutRedirectUri: '/' }).subscribe();
    })();
  }

  private checkAndSetActiveAccount(): void {
    const activeAccount = this.msalService.instance.getActiveAccount();
    if (!activeAccount) {
      const accounts = this.msalService.instance.getAllAccounts();
      if (accounts.length > 0) {
        this.msalService.instance.setActiveAccount(accounts[0]);
      }
    }
  }

  private updateAuthState(): void {
    const accounts = this.msalService.instance.getAllAccounts();
    this.isAuthenticated.set(accounts.length > 0);

    const active = this.msalService.instance.getActiveAccount();
    if (active) {
      this.user.set({
        name: active.name ?? '',
        email: active.username,
        oid: active.localAccountId,
        username: active.username,
      });
    } else {
      this.user.set(null);
    }
  }
}
