import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, shareReplay } from 'rxjs';
import {
  ClaimDetail,
  ClaimStatus,
  ClaimSummary,
  CreateClaimRequest,
  Driver,
  Vehicle,
  Vendor,
} from './models';

/** Thin typed wrapper over the claims endpoints of the ASP.NET Core API. */
@Injectable({ providedIn: 'root' })
export class ClaimsApi {
  private readonly http = inject(HttpClient);

  list(): Observable<ClaimSummary[]> {
    return this.http.get<ClaimSummary[]>('/api/claims');
  }

  get(id: number): Observable<ClaimDetail> {
    return this.http.get<ClaimDetail>(`/api/claims/${id}`);
  }

  create(request: CreateClaimRequest): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>('/api/claims', request);
  }

  assignVendor(id: number, vendorId: number): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`/api/claims/${id}/assign-vendor`, { vendorId });
  }

  changeStatus(id: number, status: ClaimStatus, note?: string): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`/api/claims/${id}/status`, { status, note });
  }
}

/** Reference data for dropdowns. It rarely changes, so each list is fetched once and shared. */
@Injectable({ providedIn: 'root' })
export class LookupsApi {
  private readonly http = inject(HttpClient);

  readonly vehicles$ = this.http.get<Vehicle[]>('/api/vehicles').pipe(shareReplay(1));
  readonly drivers$ = this.http.get<Driver[]>('/api/drivers').pipe(shareReplay(1));
  readonly vendors$ = this.http.get<Vendor[]>('/api/vendors').pipe(shareReplay(1));
}
