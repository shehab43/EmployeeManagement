import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subject, catchError, map, of, startWith, switchMap } from 'rxjs';
import { EmployeeApi, EmployeePayslipResult } from '../employee-api';

type PayslipState = { kind: 'idle' } | { kind: 'loading' } | { kind: 'failure'; message: string }
  | { kind: 'ready'; payslip: EmployeePayslipResult };

@Component({
  imports: [RouterLink],
  selector: 'app-employee-payslip',
  styleUrl: './employee-payslip.css',
  templateUrl: './employee-payslip.html',
})
export class EmployeePayslip {
  private readonly api = inject(EmployeeApi);
  private readonly route = inject(ActivatedRoute);
  private readonly requests = new Subject<string | null>();
  protected readonly month = signal(new Date().toISOString().slice(0, 7));
  protected readonly monthError = signal(false);
  protected readonly state = signal<PayslipState>({ kind: 'idle' });
  private readonly monthInput = viewChild.required<ElementRef<HTMLInputElement>>('monthInput');
  private readonly resultHeading = viewChild.required<ElementRef<HTMLHeadingElement>>('resultHeading');

  constructor() {
    this.route.paramMap.pipe(
      switchMap(params => this.requests.pipe(
        switchMap(month => month === null ? of<PayslipState>({ kind: 'idle' }) :
          this.api.payslip(params.get('id') ?? '', month).pipe(
            map(payslip => ({ kind: 'ready', payslip }) as PayslipState),
            catchError(error => of<PayslipState>({ kind: 'failure', message: this.errorMessage(error) })),
            startWith<PayslipState>({ kind: 'loading' }),
          )),
        startWith<PayslipState>({ kind: 'idle' }),
      )),
      takeUntilDestroyed(),
    ).subscribe(state => this.state.set(state));
  }

  protected changeMonth(value: string): void {
    this.month.set(value);
    this.monthError.set(false);
    this.requests.next(null);
  }

  protected calculate(event: Event): void {
    event.preventDefault();
    if (!/^(?!0000)[0-9]{4}-(0[1-9]|1[0-2])$/.test(this.month())) {
      this.requests.next(null);
      this.monthError.set(true);
      this.monthInput().nativeElement.focus();
      return;
    }
    this.monthError.set(false);
    this.resultHeading().nativeElement.focus();
    this.requests.next(this.month());
  }

  private errorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const code: unknown = error.error?.code;
      if (code === 'Employee.Inactive') return 'This employee is currently inactive and cannot receive a payslip for any month.';
      if (code === 'Employee.NotYetHired') return 'Select the hire month or a later month for this employee.';
      if (code === 'Employee.NotFound' || error.status === 404) return 'Employee was not found. Return to the employee list.';
      if (error.status === 400) return 'Select a valid payroll month and try again.';
    }
    return 'The payslip could not be calculated. Check your connection and try again.';
  }
}
