import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Employee,
  EmployeeQuery,
  PagedResult,
  SaveEmployeePayload
} from '../models/employee.models';
import { Payslip } from '../models/payroll.models';

@Injectable({ providedIn: 'root' })
export class EmployeeApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/employees`;

  getEmployees(query: EmployeeQuery): Observable<PagedResult<Employee>> {
    let params = new HttpParams()
      .set('pageNumber', query.pageNumber)
      .set('pageSize', query.pageSize);

    const normalizedSearch = query.searchTerm?.trim().replace(/\s+/g, ' ');
    if (normalizedSearch) {
      params = params.set('searchTerm', normalizedSearch);
    }
    if (query.department?.trim()) {
      params = params.set('department', query.department.trim());
    }
    if (query.status) {
      params = params.set('status', query.status);
    }

    return this.http.get<PagedResult<Employee>>(this.baseUrl, { params });
  }

  getDepartments(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}/departments`);
  }

  getEmployeeById(id: string): Observable<Employee> {
    return this.http.get<Employee>(`${this.baseUrl}/${id}`);
  }

  createEmployee(payload: SaveEmployeePayload): Observable<Employee> {
    return this.http.post<Employee>(this.baseUrl, payload);
  }

  updateEmployee(id: string, payload: SaveEmployeePayload): Observable<Employee> {
    return this.http.put<Employee>(`${this.baseUrl}/${id}`, payload);
  }

  deleteEmployee(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  getPayslip(employeeId: string, month: string): Observable<Payslip> {
    const params = new HttpParams().set('month', month);
    return this.http.get<Payslip>(`${this.baseUrl}/${employeeId}/payslip`, { params });
  }
}

