import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed, fakeAsync, tick } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { EmployeeDirectoryComponent, normalizeSearchQuery } from './employee-directory.component';

describe('EmployeeDirectoryComponent Search Resilience', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EmployeeDirectoryComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('normalizes whitespace by trimming and collapsing repeated internal spaces', () => {
    expect(normalizeSearchQuery('   Ahmed    Hamdi  ')).toBe('Ahmed Hamdi');
    expect(normalizeSearchQuery('    ')).toBe('');
  });

  it('debounces rapid typing, deduplicates normalized identical queries, and cancels stale requests via switchMap', fakeAsync(() => {
    const fixture = TestBed.createComponent(EmployeeDirectoryComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    // Flush initial load & departments
    httpMock.expectOne('/api/employees/departments').flush(['Engineering']);
    httpMock.expectOne('/api/employees?pageNumber=1&pageSize=8').flush({
      items: [],
      pageNumber: 1,
      pageSize: 8,
      totalCount: 0,
      totalPages: 0,
      hasPreviousPage: false,
      hasNextPage: false
    });

    // Type multiple keystrokes within debounce window -> triggers only 1 API call with collapsed spaces
    component.onSearchInput('a');
    tick(100);
    component.onSearchInput('ah');
    tick(100);
    component.onSearchInput('   ahmd    hmdi  ');
    tick(350);
    fixture.detectChanges();

    const firstSearchReq = httpMock.expectOne(
      '/api/employees?pageNumber=1&pageSize=8&searchTerm=ahmd%20hmdi'
    );
    expect(firstSearchReq.cancelled).toBeFalse();

    // Before firstSearchReq completes, user types a newer query -> switchMap cancels firstSearchReq!
    component.onSearchInput('ahmed');
    tick(350);
    fixture.detectChanges();

    expect(firstSearchReq.cancelled).toBeTrue();

    const secondSearchReq = httpMock.expectOne(
      '/api/employees?pageNumber=1&pageSize=8&searchTerm=ahmed'
    );
    secondSearchReq.flush({
      items: [],
      pageNumber: 1,
      pageSize: 8,
      totalCount: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false
    });

    // Identical normalized query (extra spaces around 'ahmed') must NOT issue a duplicate network call
    component.onSearchInput('   ahmed   ');
    tick(400);
    fixture.detectChanges();
    httpMock.expectNone('/api/employees?pageNumber=1&pageSize=8&searchTerm=ahmed');
  }));
});
