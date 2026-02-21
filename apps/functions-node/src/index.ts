import { registerDeadLetterMonitor } from './dead-letter-monitor.js';
import { registerNegotiateFunction } from './negotiate.js';
import { registerNotificationFunctions } from './notifications.js';
import { startTelemetry } from './telemetry.js';

startTelemetry();
registerNotificationFunctions();
registerNegotiateFunction();
registerDeadLetterMonitor();
