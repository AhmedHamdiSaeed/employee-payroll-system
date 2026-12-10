import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { LoginResponse } from '../models/auth.models';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should store session on login, expose role signals, and clear on logout', () => {
    spyOn(router, 'navigate').and.returnValue(Promise.resolve(true));

    const response: LoginResponse = {
      accessToken: 'jwt-token-123',
      expiresAtUtc: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
      user: {
        id: 'u-1',
        email: 'hr@payrollpro.local',
        fullName: 'Elena Vance',
        role: 'HR',
        employeeId: null
      }
    };

    service.login({ email: 'hr@payrollpro.local', password: 'HrAdmin@2026!' }).subscribe();
    const req = httpMock.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    req.flush(response);

    expect(service.isAuthenticated()).toBeTrue();
    expect(service.isHr()).toBeTrue();
    expect(service.token()).toBe('jwt-token-123');
    expect(service.getDefaultRoute()).toEqual(['/employees']);

    service.logout(true);
    expect(service.isAuthenticated()).toBeFalse();
    expect(service.token()).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('should route Employee users to their own payslip by default', () => {
    const response: LoginResponse = {
      accessToken: 'jwt-emp',
      expiresAtUtc: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
      user: {
        id: 'u-2',
        email: 'maya.lin@payrollpro.local',
        fullName: 'Maya Lin',
        role: 'Employee',
        employeeId: 'emp-maya'
      }
    };

    service.login({ email: 'maya.lin@payrollpro.local', password: 'Employee@2026!' }).subscribe();
    httpMock.expectOne('/api/auth/login').flush(response);

    expect(service.isHr()).toBeFalse();
    expect(service.isEmployee()).toBeTrue();
    expect(service.getDefaultRoute()).toEqual(['/employees', 'emp-maya', 'payslip']);
  });
});

