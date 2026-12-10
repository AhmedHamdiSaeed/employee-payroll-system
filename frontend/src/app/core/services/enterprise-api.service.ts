import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/employee.models';
import {
  AuditLogEntry,
  Branch,
  CompanyAsset,
  CreatePayrollAdjustmentPayload,
  DepartmentEntity,
  DocumentCategory,
  EmployeeDocument,
  EmployeeLoan,
  EosbCalculation,
  ImportBatch,
  JobTitleEntity,
  LeaveRequest,
  LeaveType,
  NotificationLog,
  OrgChartNode,
  PayrollAdjustment,
  PayrollAnalytics,
  PayrollConfiguration,
  PayrollRunDetail,
  PayrollRunSummary,
  PublicHoliday,
  TerminationReason,
  UpdatePayrollConfigurationPayload
} from '../models/enterprise.models';

@Injectable({ providedIn: 'root' })
export class EnterpriseApiService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiBaseUrl;

  // Payroll Runs & Exports
  getPayrollRuns(): Observable<PayrollRunSummary[]> {
    return this.http.get<PayrollRunSummary[]>(`${this.api}/payroll-runs`);
  }

  getPayrollRunById(id: string): Observable<PayrollRunDetail> {
    return this.http.get<PayrollRunDetail>(`${this.api}/payroll-runs/${id}`);
  }

  createOrRecalculateDraftRun(payPeriod: string): Observable<PayrollRunDetail> {
    return this.http.post<PayrollRunDetail>(`${this.api}/payroll-runs`, { payPeriod });
  }

  reviewRun(id: string): Observable<PayrollRunDetail> {
    return this.http.post<PayrollRunDetail>(`${this.api}/payroll-runs/${id}/review`, {});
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

  exportRunWps(id: string): Observable<Blob> {
    return this.http.get(`${this.api}/payroll-runs/${id}/export-wps`, { responseType: 'blob' });
  }

  // Adjustments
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

  // Analytics, Settings & Audit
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

  // Spec 03: Bulk Imports
  downloadImportTemplate(sampleRows = 1, format: 'xlsx' | 'csv' = 'xlsx', multiSheet = false): Observable<Blob> {
    const params = new HttpParams()
      .set('sampleRows', sampleRows)
      .set('format', format)
      .set('multiSheet', multiSheet);
    return this.http.get(`${this.api}/imports/template`, { params, responseType: 'blob' });
  }

  getImportHistory(): Observable<ImportBatch[]> {
    return this.http.get<ImportBatch[]>(`${this.api}/imports`);
  }

  uploadEmployeesCsv(file: File): Observable<ImportBatch> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<ImportBatch>(`${this.api}/imports/employees`, form);
  }

  downloadImportReport(id: string): Observable<Blob> {
    return this.http.get(`${this.api}/imports/${id}/report`, { responseType: 'blob' });
  }

  // Spec 04: Holidays & Leaves
  getHolidays(): Observable<PublicHoliday[]> {
    return this.http.get<PublicHoliday[]>(`${this.api}/holidays`);
  }

  createHoliday(payload: { name: string; date: string; isRecurring: boolean }): Observable<PublicHoliday> {
    return this.http.post<PublicHoliday>(`${this.api}/holidays`, payload);
  }

  deleteHoliday(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/holidays/${id}`);
  }

  getLeaves(): Observable<LeaveRequest[]> {
    return this.http.get<LeaveRequest[]>(`${this.api}/leaves`);
  }

  submitLeave(payload: {
    employeeId: string;
    leaveType: LeaveType;
    startDate: string;
    endDate: string;
    reason: string;
  }): Observable<LeaveRequest> {
    return this.http.post<LeaveRequest>(`${this.api}/leaves`, payload);
  }

  approveLeave(id: string): Observable<LeaveRequest> {
    return this.http.post<LeaveRequest>(`${this.api}/leaves/${id}/approve`, {});
  }

  rejectLeave(id: string): Observable<LeaveRequest> {
    return this.http.post<LeaveRequest>(`${this.api}/leaves/${id}/reject`, {});
  }

  // Spec 05: Organization Master
  getBranches(): Observable<Branch[]> {
    return this.http.get<Branch[]>(`${this.api}/organization/branches`);
  }

  createBranch(payload: { code: string; name: string; city: string; country: string }): Observable<Branch> {
    return this.http.post<Branch>(`${this.api}/organization/branches`, payload);
  }

  deleteBranch(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/organization/branches/${id}`);
  }

  getOrgDepartments(): Observable<DepartmentEntity[]> {
    return this.http.get<DepartmentEntity[]>(`${this.api}/organization/departments`);
  }

  createOrgDepartment(payload: { code: string; name: string; costCenter: string }): Observable<DepartmentEntity> {
    return this.http.post<DepartmentEntity>(`${this.api}/organization/departments`, payload);
  }

  deleteOrgDepartment(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/organization/departments/${id}`);
  }

  getJobTitles(): Observable<JobTitleEntity[]> {
    return this.http.get<JobTitleEntity[]>(`${this.api}/organization/job-titles`);
  }

  createJobTitle(payload: { code: string; title: string }): Observable<JobTitleEntity> {
    return this.http.post<JobTitleEntity>(`${this.api}/organization/job-titles`, payload);
  }

  deleteJobTitle(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/organization/job-titles/${id}`);
  }

  getOrgChart(): Observable<OrgChartNode[]> {
    return this.http.get<OrgChartNode[]>(`${this.api}/organization/chart`);
  }

  // Spec 06: Loans
  getLoans(): Observable<EmployeeLoan[]> {
    return this.http.get<EmployeeLoan[]>(`${this.api}/loans`);
  }

  createLoan(payload: {
    employeeId: string;
    title: string;
    principalAmount: number;
    monthlyInstallment: number;
    startPayPeriod: string;
  }): Observable<EmployeeLoan> {
    return this.http.post<EmployeeLoan>(`${this.api}/loans`, payload);
  }

  cancelLoan(id: string): Observable<EmployeeLoan> {
    return this.http.post<EmployeeLoan>(`${this.api}/loans/${id}/cancel`, {});
  }

  // Spec 07: Notifications
  getNotifications(): Observable<NotificationLog[]> {
    return this.http.get<NotificationLog[]>(`${this.api}/notifications`);
  }

  // Spec 08: Documents & Assets
  getDocuments(employeeId: string): Observable<EmployeeDocument[]> {
    return this.http.get<EmployeeDocument[]>(`${this.api}/employees/${employeeId}/documents`);
  }

  addDocument(payload: {
    employeeId: string;
    title: string;
    category: DocumentCategory;
    fileName: string;
    expiresOn: string | null;
  }): Observable<EmployeeDocument> {
    return this.http.post<EmployeeDocument>(`${this.api}/documents`, payload);
  }

  deleteDocument(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/documents/${id}`);
  }

  getAssets(): Observable<CompanyAsset[]> {
    return this.http.get<CompanyAsset[]>(`${this.api}/assets`);
  }

  createAsset(payload: { assetTag: string; name: string; category: string }): Observable<CompanyAsset> {
    return this.http.post<CompanyAsset>(`${this.api}/assets`, payload);
  }

  assignAsset(assetId: string, employeeId: string): Observable<CompanyAsset> {
    return this.http.post<CompanyAsset>(`${this.api}/assets/${assetId}/assign`, { employeeId });
  }

  returnAsset(assetId: string): Observable<CompanyAsset> {
    return this.http.post<CompanyAsset>(`${this.api}/assets/${assetId}/return`, {});
  }

  // Spec 09: EOSB Gratuity
  calculateEosb(employeeId: string, terminationDate: string, reason: TerminationReason): Observable<EosbCalculation> {
    const params = new HttpParams().set('terminationDate', terminationDate).set('reason', reason);
    return this.http.get<EosbCalculation>(`${this.api}/employees/${employeeId}/eosb`, { params });
  }
}
