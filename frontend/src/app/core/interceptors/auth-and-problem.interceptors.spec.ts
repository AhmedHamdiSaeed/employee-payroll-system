import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ApiProblemError } from '../models/problem-details.models';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';
import { authInterceptor } from './auth.interceptor';
import { problemDetailsInterceptor } from './problem-details.interceptor';

describe('HTTP Interceptors', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let toastService: ToastService;
  let logoutSpy: jasmine.Spy;

  beforeEach(() => {
    logoutSpy = jasmine.createSpy('logout');
    TestBed.configureTestingModule({
      providers: [
        ToastService,
        {
          provide: AuthService,
          useValue: {
            token: signal('test-jwt-token'),
            logout: logoutSpy
          }
        },
        provideHttpClient(withInterceptors([authInterceptor, problemDetailsInterceptor])),
        provideHttpClientTesting()
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    toastService = TestBed.inject(ToastService);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('authInterceptor attaches Bearer token for /api requests only', () => {
    http.get('/api/employees').subscribe();
    const apiReq = httpMock.expectOne('/api/employees');
    expect(apiReq.request.headers.get('Authorization')).toBe('Bearer test-jwt-token');
    apiReq.flush({});

    http.get('/assets/config.json').subscribe();
    const assetReq = httpMock.expectOne('/assets/config.json');
    expect(assetReq.request.headers.has('Authorization')).toBeFalse();
    assetReq.flush({});
  });

  it('problemDetailsInterceptor parses RFC 7807 errors and triggers toast', () => {
    let caughtError: unknown;
    http.post('/api/employees', {}).subscribe({
      error: (err) => {
        caughtError = err;
      }
    });

    const req = httpMock.expectOne('/api/employees');
    req.flush(
      {
        status: 400,
        title: 'Validation failed',
        detail: 'One or more validation errors occurred.',
        code: 'validation_failed',
        errors: { email: ['A valid email address is required.'] }
      },
      { status: 400, statusText: 'Bad Request' }
    );

    expect(caughtError instanceof ApiProblemError).toBeTrue();
    const apiErr = caughtError as ApiProblemError;
    expect(apiErr.status).toBe(400);
    expect(apiErr.fieldErrors['email']).toEqual(['A valid email address is required.']);
    expect(toastService.toasts().length).toBe(1);
    expect(toastService.toasts()[0].variant).toBe('error');
  });

  it('problemDetailsInterceptor logs out user on 401 for non-login endpoints', () => {
    http.get('/api/employees').subscribe({ error: () => {} });
    const req = httpMock.expectOne('/api/employees');
    req.flush({ status: 401, title: 'Unauthorized', detail: 'Token expired.' }, { status: 401, statusText: 'Unauthorized' });

    expect(logoutSpy).toHaveBeenCalledWith(true);
  });

  it('problemDetailsInterceptor shows friendly message when backend proxy returns 500 without ProblemDetails', () => {
    let caughtError: unknown;
    http.post('/api/auth/login', {}).subscribe({
      error: (err) => {
        caughtError = err;
      }
    });

    const req = httpMock.expectOne('/api/auth/login');
    req.flush('', { status: 500, statusText: 'Internal Server Error' });

    expect(caughtError instanceof ApiProblemError).toBeTrue();
    const apiErr = caughtError as ApiProblemError;
    expect(apiErr.title).toBe('Backend API Unavailable');
    expect(apiErr.detail).toContain('http://localhost:5050');
  });
});

