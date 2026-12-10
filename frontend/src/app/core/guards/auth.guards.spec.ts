import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree, convertToParamMap, provideRouter } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';
import { authGuard, employeeResourceGuard, guestGuard, hrGuard } from './auth.guards';

describe('auth.guards', () => {
  const dummyState = {} as RouterStateSnapshot;

  function configureAuthMock(opts: {
    authenticated: boolean;
    hr: boolean;
    employeeId: string | null;
    defaultRoute: string[];
  }) {
    const mockAuth = {
      isAuthenticated: signal(opts.authenticated),
      isHr: signal(opts.hr),
      employeeId: signal(opts.employeeId),
      getDefaultRoute: () => opts.defaultRoute
    };

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        ToastService,
        { provide: AuthService, useValue: mockAuth }
      ]
    });
  }

  it('authGuard redirects unauthenticated users to /login', () => {
    configureAuthMock({ authenticated: false, hr: false, employeeId: null, defaultRoute: ['/login'] });

    const result = TestBed.runInInjectionContext(() => authGuard({} as ActivatedRouteSnapshot, dummyState));
    expect(result instanceof UrlTree).toBeTrue();
    expect((result as UrlTree).toString()).toBe('/login');
  });

  it('hrGuard blocks Employee role and redirects to their payslip', () => {
    configureAuthMock({
      authenticated: true,
      hr: false,
      employeeId: 'emp-1',
      defaultRoute: ['/employees', 'emp-1', 'payslip']
    });

    const result = TestBed.runInInjectionContext(() => hrGuard({} as ActivatedRouteSnapshot, dummyState));
    expect(result instanceof UrlTree).toBeTrue();
    expect((result as UrlTree).toString()).toBe('/employees/emp-1/payslip');
  });

  it('employeeResourceGuard allows self payslip and blocks other employee IDs', () => {
    configureAuthMock({
      authenticated: true,
      hr: false,
      employeeId: 'emp-1',
      defaultRoute: ['/employees', 'emp-1', 'payslip']
    });

    const ownRoute = { paramMap: convertToParamMap({ id: 'emp-1' }) } as ActivatedRouteSnapshot;
    const otherRoute = { paramMap: convertToParamMap({ id: 'emp-2' }) } as ActivatedRouteSnapshot;

    const ownResult = TestBed.runInInjectionContext(() => employeeResourceGuard(ownRoute, dummyState));
    const otherResult = TestBed.runInInjectionContext(() => employeeResourceGuard(otherRoute, dummyState));

    expect(ownResult).toBeTrue();
    expect(otherResult instanceof UrlTree).toBeTrue();
    expect((otherResult as UrlTree).toString()).toBe('/employees/emp-1/payslip');
  });

  it('guestGuard redirects authenticated HR user to /employees', () => {
    configureAuthMock({ authenticated: true, hr: true, employeeId: null, defaultRoute: ['/employees'] });

    const result = TestBed.runInInjectionContext(() => guestGuard({} as ActivatedRouteSnapshot, dummyState));
    expect(result instanceof UrlTree).toBeTrue();
    expect((result as UrlTree).toString()).toBe('/employees');
  });
});

