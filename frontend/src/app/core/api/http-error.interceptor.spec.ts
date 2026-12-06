import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ERROR_MESSAGES } from '../constants/messages.constants';
import { Logger } from '../logging/logger.service';
import { ApiError } from './api-error';
import { httpErrorInterceptor } from './http-error.interceptor';

describe('httpErrorInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let logged: { message: string; context?: Record<string, unknown> }[];

  beforeEach(() => {
    logged = [];
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([httpErrorInterceptor])),
        provideHttpClientTesting(),
        {
          provide: Logger,
          useValue: {
            error: (message: string, context?: Record<string, unknown>) =>
              logged.push({ message, context }),
          },
        },
      ],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  function failWith(status: number, body: object | string | null = null): unknown {
    let caught: unknown;
    http
      .get('/api/stories', { params: { page: 1 } })
      .subscribe({ error: (e: unknown) => (caught = e) });
    controller.expectOne(() => true).flush(body, { status, statusText: 'Error' });
    return caught;
  }

  it('turns HTTP failures into an ApiError with a friendly message and the trace id', () => {
    const error = failWith(503, {
      title: 'Stories are temporarily unavailable',
      traceId: '00-abc-01',
    });

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({
      status: 503,
      userMessage: ERROR_MESSAGES.unavailable,
      traceId: '00-abc-01',
    });
  });

  it('maps rate limiting (429) to its own message', () => {
    expect(failWith(429)).toMatchObject({ userMessage: ERROR_MESSAGES.tooManyRequests });
  });

  it('logs each failure once with request details but never the response body', () => {
    failWith(500, { title: 'An unexpected error occurred', traceId: 't-1', detail: 'secret' });

    expect(logged).toHaveLength(1);
    expect(logged[0].context).toEqual({
      method: 'GET',
      url: '/api/stories?page=1',
      status: 500,
      traceId: 't-1',
    });
  });

  it('copes with a body that is not ProblemDetails', () => {
    expect(failWith(502, 'Bad gateway')).toMatchObject({ status: 502, traceId: undefined });
  });

  it('leaves successful responses untouched', () => {
    let body: unknown;
    http.get('/api/stories').subscribe((b) => (body = b));
    controller.expectOne(() => true).flush({ ok: true });

    expect(body).toEqual({ ok: true });
    expect(logged).toEqual([]);
  });
});
