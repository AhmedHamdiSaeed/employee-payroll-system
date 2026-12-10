import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/employee.models';
import {
  AuditLogEntry,
  CreatePayrollAdjustmentPayload,
  PayrollAdjustment,
  PayrollAnalytics,
  PayrollConfiguration,
  PayrollRunDetail,
  PayrollRunSummary,
  UpdatePayrollConfigurationPayload
} from '../models/enterprise.models';

@Injectable({ providedIn: 'root' })
export class EnterpriseApiService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiBaseUrl;

  getPayrollRuns(): Observable<PayrollRunSummary[]> {
    return this.http.get<PayrollRunSummary[]>(`${this.api}/payroll-runs`);
  }

  getPayrollRunById(id: string): Observable<PayrollRunDetail> {
    return this.http.get<PayrollRunDetail>(`${this.api}/payroll-runs/${id}`);
  }

  createOrRecalculateDraftRun(payPeriod: string): Observable<PayrollRunDetail> {
    return this.http.post<PayrollRunDetail>(`${this.api}/payroll-runs`, { payPeriod });
  }

  finalizeRun(id: string): Observable<PayrollRunDetail> {
    return this.http.post<PayrollRunDetail>(`${this.api}/payroll-runs/${id}/finalize`, {});
  }

  markRunPaid(id: string): Observable<PayrollRunDetail> {
    return this.http.post<PayrollRunDetail>(`${this.api}/payroll-runs/${id}/mark-paid`, {});
  }

  exportRunCsv(id: string): Observable<Blob> {
    return this.http.get(`${this.api}/payroll-runs/${id}/export-csv`, { responseType: 'blob' });
  }

  getAdjustments(employeeId: string, month: string): Observable<PayrollAdjustment[]> {
    const params = new HttpParams().set('month', month);
    return this.http.get<PayrollAdjustment[]>(`${this.api}/employees/${employeeId}/adjustments`, { params });
  }

  createAdjustment(payload: CreatePayrollAdjustmentPayload): Observable<PayrollAdjustment> {
    return this.http.post<PayrollAdjustment>(`${this.api}/adjustments`, payload);
  }

  deleteAdjustment(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/adjustments/${id}`);
  }

  getAnalytics(month: string): Observable<PayrollAnalytics> {
    const params = new HttpParams().set('month', month);
    return this.http.get<PayrollAnalytics>(`${this.api}/analytics`, { params });
  }

  getPayrollSettings(): Observable<PayrollConfiguration> {
    return this.http.get<PayrollConfiguration>(`${this.api}/settings/payroll`);
  }

  updatePayrollSettings(payload: UpdatePayrollConfigurationPayload): Observable<PayrollConfiguration> {
    return this.http.put<PayrollConfiguration>(`${this.api}/settings/payroll`, payload);
  }

  getAuditLogs(pageNumber = 1, pageSize = 15, entityType = ''): Observable<PagedResult<AuditLogEntry>> {
    let params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    if (entityType.trim()) {
      params = params.set('entityType', entityType.trim());
    }
    return this.http.get<PagedResult<AuditLogEntry>>(`${this.api}/audit-logs`, { params });
  }
}

