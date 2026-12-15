import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { makeDetail, makeSummary } from '../../testing/fixtures';
import { ClaimsApi, LookupsApi } from './claims-api';
import { apiErrorMessage } from './api-error';
import { HttpErrorResponse } from '@angular/common/http';

describe('ClaimsApi', () => {
  let api: ClaimsApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(ClaimsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists claims', () => {
    let result: unknown;
    api.list().subscribe((claims) => (result = claims));

    const req = http.expectOne('/api/claims');
    expect(req.request.method).toBe('GET');
    req.flush([makeSummary()]);

    expect(result).toEqual([makeSummary()]);
  });

  it('assigns a vendor with the vendor id in the body', () => {
    api.assignVendor(7, 3).subscribe();

    const req = http.expectOne('/api/claims/7/assign-vendor');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ vendorId: 3 });
    req.flush(makeDetail());
  });

  it('changes status with an optional note', () => {
    api.changeStatus(7, 'InRepair', 'Parts ordered').subscribe();

    const req = http.expectOne('/api/claims/7/status');
    expect(req.request.body).toEqual({ status: 'InRepair', note: 'Parts ordered' });
    req.flush(makeDetail());
  });

  it('shares one request for reference data across subscribers', () => {
    const lookups = TestBed.inject(LookupsApi);
    lookups.vendors$.subscribe();
    lookups.vendors$.subscribe();

    http.expectOne('/api/vendors').flush([]);
  });
});

describe('apiErrorMessage', () => {
  it('prefers the ProblemDetails detail', () => {
    const error = new HttpErrorResponse({
      status: 409,
      error: { title: 'Conflict', detail: "A claim in 'Closed' cannot move to 'InRepair'." },
    });

    expect(apiErrorMessage(error)).toBe("A claim in 'Closed' cannot move to 'InRepair'.");
  });

  it('joins validation errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { Location: ['The Location field is required.'] } },
    });

    expect(apiErrorMessage(error)).toBe('The Location field is required.');
  });

  it('explains an unreachable API', () => {
    expect(apiErrorMessage(new HttpErrorResponse({ status: 0 }))).toContain('Cannot reach');
  });
});
