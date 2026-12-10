import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { EnterpriseApiService } from './enterprise-api.service';

describe('EnterpriseApiService', () => {
  let service: EnterpriseApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(EnterpriseApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('calls reviewRun, exportRunWps, loans, leaves, assets, and eosb endpoints correctly', () => {
    service.reviewRun('run-1').subscribe();
    expect(httpMock.expectOne('/api/payroll-runs/run-1/review').request.method).toBe('POST');

    service.exportRunWps('run-1').subscribe();
    expect(httpMock.expectOne('/api/payroll-runs/run-1/export-wps').request.method).toBe('GET');

    service.getLoans().subscribe();
    expect(httpMock.expectOne('/api/loans?pageNumber=1&pageSize=20').request.method).toBe('GET');

    service.getLeaves().subscribe();
    expect(httpMock.expectOne('/api/leaves?pageNumber=1&pageSize=20').request.method).toBe('GET');

    service.getAssets().subscribe();
    expect(httpMock.expectOne('/api/assets?pageNumber=1&pageSize=20').request.method).toBe('GET');

    service.calculateEosb('emp-1', '2028-01-01', 'Resignation').subscribe();
    expect(httpMock.expectOne('/api/employees/emp-1/eosb?terminationDate=2028-01-01&reason=Resignation').request.method).toBe('GET');

    service.downloadImportTemplate().subscribe();
    expect(httpMock.expectOne('/api/imports/template').request.method).toBe('GET');

    service.getPayrollRuns(2, 10).subscribe();
    expect(httpMock.expectOne('/api/payroll-runs?pageNumber=2&pageSize=10').request.method).toBe('GET');

    service.getImportHistory(1, 5).subscribe();
    expect(httpMock.expectOne('/api/imports?pageNumber=1&pageSize=5').request.method).toBe('GET');
  });
});

