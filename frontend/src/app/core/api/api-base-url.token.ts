import { InjectionToken } from '@angular/core';
import { environment } from '../../../environments/environment';

/** Base URL of the backend API. Injected (not imported) so tests and environments can override it. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => environment.apiBaseUrl,
});
