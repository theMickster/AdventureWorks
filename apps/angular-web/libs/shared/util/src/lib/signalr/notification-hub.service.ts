import { Injectable } from '@angular/core';
import { SignalRHubConfig } from '../environment/environment.model';
import { HubConnectionService } from './hub-connection.service';

/** Matches `USER_ID_HEADER` in the Notification Hub's negotiate function. */
const USER_ID_HEADER = 'x-notification-user-id';

/** Connection to the Notification Hub, which pushes domain events. Does nothing where no hub is configured. */
@Injectable({ providedIn: 'root' })
export class NotificationHubService extends HubConnectionService {
  override async connect(): Promise<void> {
    if (!this.hubConfig()?.hubUrl) {
      return;
    }

    await super.connect();
  }

  protected hubConfig(): SignalRHubConfig | undefined {
    return this.environment.notificationHub;
  }

  protected override requestHeaders(): Record<string, string> {
    return { [USER_ID_HEADER]: this.activeAccount().localAccountId };
  }
}
