import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BehaviorSubject, catchError, map, of, startWith, switchMap } from 'rxjs';
import { EmployeeApi, EmployeePage } from '../employee-api';

type ListState = { kind: 'loading' } | { kind: 'failure' } | { kind: 'ready'; page: EmployeePage };
@Component({
  selector: 'app-employee-list',
  imports: [RouterLink],
  styleUrl: './employee-list.css',
  templateUrl: './employee-list.html',
})
export class EmployeeList {
  private readonly api = inject(EmployeeApi);
  private readonly requests = new BehaviorSubject({ pageNumber: 1, search: '' });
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
    ).subscribe(state => this.state.set(state));
  }
  protected search(event: Event, value: string): void {
    event.preventDefault();
    this.requests.next({ pageNumber: 1, search: value.trim() });
  }
  protected navigate(pageNumber: number): void {
    this.resultsHeading().nativeElement.focus();
    this.requests.next({ ...this.requests.value, pageNumber });
  }
  protected retry(): void {
    this.resultsHeading().nativeElement.focus();
    this.requests.next(this.requests.value);
  }
}
