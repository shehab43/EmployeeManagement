import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BehaviorSubject, catchError, map, of, startWith, switchMap } from 'rxjs';
import { EmployeeApi, EmployeePage, EmployeeSummary } from '../employee-api';

type ListState = { kind: 'loading' } | { kind: 'failure' } | { kind: 'ready'; page: EmployeePage };
@Component({
  selector: 'app-employee-list',
  imports: [RouterLink],
  styleUrl: './employee-list.css',
  templateUrl: './employee-list.html',
})
export class EmployeeList {
  private readonly api = inject(EmployeeApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly deletingId = signal<string | null>(null);
  protected readonly deleteMessage = signal('');
  protected readonly deleteError = signal('');
  private readonly requests = new BehaviorSubject({ pageNumber: 1, search: '', backtrackIfEmpty: false });
  protected readonly state = signal<ListState>({ kind: 'loading' });
  private readonly resultsHeading = viewChild.required<ElementRef<HTMLHeadingElement>>('resultsHeading');
  constructor() {
    this.requests.pipe(
      switchMap(request => this.api.list(request.pageNumber, request.search).pipe(
        map(page => ({ kind: 'ready', page }) as ListState),
        catchError(() => of<ListState>({ kind: 'failure' })),
        startWith<ListState>({ kind: 'loading' }),
      )),
      takeUntilDestroyed(),
    ).subscribe(state => {
      const request = this.requests.value;
      if (state.kind === 'ready' && state.page.items.length === 0 && request.backtrackIfEmpty && request.pageNumber > 1) {
        this.requests.next({ ...request, pageNumber: request.pageNumber - 1 });
      } else {
        this.state.set(state);
      }
    });
  }
  protected search(event: Event, value: string): void {
    event.preventDefault();
    if (this.deletingId()) return;
    this.requests.next({ pageNumber: 1, search: value.trim(), backtrackIfEmpty: false });
  }
  protected navigate(pageNumber: number): void {
    if (this.deletingId()) return;
    this.resultsHeading().nativeElement.focus();
    this.requests.next({ ...this.requests.value, pageNumber, backtrackIfEmpty: false });
  }
  protected retry(): void {
    this.resultsHeading().nativeElement.focus();
    this.requests.next(this.requests.value);
  }
  protected deleteEmployee(employee: EmployeeSummary): void {
    if (this.deletingId() || !window.confirm(`Delete ${employee.fullName}? This employee will no longer be available.`)) return;
    this.deletingId.set(employee.id);
    this.deleteMessage.set('Deleting employee…');
    this.deleteError.set('');
    this.api.delete(employee.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.deletingId.set(null);
        this.deleteMessage.set('Employee deleted.');
        this.resultsHeading().nativeElement.focus();
        this.requests.next({ ...this.requests.value, backtrackIfEmpty: true });
      },
      error: () => {
        this.deletingId.set(null);
        this.deleteMessage.set('');
        this.deleteError.set('Employee could not be deleted. Check your connection and try again.');
        this.resultsHeading().nativeElement.focus();
      },
    });
  }
}
