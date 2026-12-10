import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('should require valid email and password and allow quick-fill demo credentials', () => {
    const fixture = TestBed.createComponent(LoginComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    component.submit();
    expect(component.form.invalid).toBeTrue();

    component.fillDemoCredentials('hr@payrollpro.local', 'HrAdmin@2026!');
    expect(component.form.valid).toBeTrue();
    expect(component.form.controls.email.value).toBe('hr@payrollpro.local');
  });

  it('should submit credentials and navigate to default route on success', () => {
    const fixture = TestBed.createComponent(LoginComponent);
    const component = fixture.componentInstance;
    const httpMock = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    spyOn(router, 'navigate').and.returnValue(Promise.resolve(true));

    component.fillDemoCredentials('hr@payrollpro.local', 'HrAdmin@2026!');
    component.submit();

    const req = httpMock.expectOne('/api/auth/login');
    req.flush({
      accessToken: 'jwt-ok',
      expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
      user: {
        id: 'u1',
        email: 'hr@payrollpro.local',
        fullName: 'Elena Vance',
        role: 'HR',
        employeeId: null
      }
    });

    expect(router.navigate).toHaveBeenCalledWith(['/employees']);
    httpMock.verify();
  });
});

