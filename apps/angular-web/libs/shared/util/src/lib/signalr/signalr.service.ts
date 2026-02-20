import { Injectable } from '@angular/core';
import { SignalRHubConfig } from '../environment/environment.model';
import { HubConnectionService } from './hub-connection.service';

/** Connection to the API's dashboard hub. */
@Injectable({ providedIn: 'root' })
export class SignalrService extends HubConnectionService {
  protected hubConfig(): SignalRHubConfig | undefined {
    return this.environment.signalr;
  }
}
