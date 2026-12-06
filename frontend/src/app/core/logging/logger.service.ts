import { Injectable } from '@angular/core';

/**
 * One place for client-side logging. It writes to the console today; sending errors to a
 * monitoring service later (e.g. Application Insights) only means changing this class.
 */
@Injectable({ providedIn: 'root' })
export class Logger {
  error(message: string, context?: Record<string, unknown>): void {
    console.error(message, context ?? {});
  }
}
