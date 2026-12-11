import { Component, DestroyRef, ElementRef, Injector, afterNextRender, computed, inject, signal, viewChild, viewChildren } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormField, applyEach, disabled, email, form, maxLength, required, validate } from '@angular/forms/signals';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { EMPTY, Subscription, catchError, forkJoin, of, switchMap } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { EmployeeApi } from '../employee-api';
import type { DepartmentOption, EmployeeDetail, EmployeeWrite, PayComponentKind, PayComponentTypeOption } from '../employee-api';

type EditorRow = { payComponentTypeId: string; amount: string; kind: PayComponentKind };
type EditorModel = Omit<EmployeeWrite, 'payComponents'> & { payComponents: EditorRow[] };

function validMoney(value: string, positive = false): boolean {
  return /^[0-9]+(?:\.[0-9]{1,2})?$/.test(value)
    && value.split('.')[0].replace(/^0+/, '').length <= 16
    && (!positive || /[1-9]/.test(value));
}

@Component({
  selector: 'app-employee-create', imports: [FormField, RouterLink],
  templateUrl: './employee-create.html', styleUrl: './employee-create.css',
})
export class EmployeeCreate {
  private readonly api = inject(EmployeeApi);
  private readonly route = inject(ActivatedRoute);
  private loadingSubscription?: Subscription;
  protected readonly editId = signal<string | undefined>(undefined);
  private readonly destroyRef = inject(DestroyRef);
  private readonly heading = viewChild.required<ElementRef<HTMLHeadingElement>>('heading');
  private readonly injector = inject(Injector);
  private readonly componentTypes = viewChildren<ElementRef<HTMLSelectElement>>('componentType');
  private readonly addButtons = viewChildren<ElementRef<HTMLButtonElement>>('addButton');
  protected readonly departments = signal<readonly DepartmentOption[]>([]);
  private readonly types = signal<readonly PayComponentTypeOption[]>([]);
  protected readonly catalogState = signal<'loading' | 'ready' | 'failure' | 'not-found'>('loading');
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly failure = signal('');
  protected readonly saved = signal<EmployeeDetail | undefined>(undefined);
  private readonly serverErrors = signal<Record<string, string>>({});
  protected readonly model = signal<EditorModel>({ fullName: '', email: '', jobTitle: '', departmentId: '', hireDate: '',
    baseMonthlySalary: '', status: 'Active', payComponents: [] });
  protected readonly employeeForm = form(this.model, path => {
    disabled(path, () => this.saving());
    required(path.fullName, { message: 'Enter a full name.' }); maxLength(path.fullName, 100);
    validate(path.fullName, ({ value }) => value().trim() ? undefined : { kind: 'required', message: 'Enter a full name.' });
    required(path.email, { message: 'Enter an email address.' }); email(path.email, { message: 'Enter a valid email address.' }); maxLength(path.email, 256);
    required(path.jobTitle, { message: 'Enter a job title.' }); maxLength(path.jobTitle, 100);
    validate(path.jobTitle, ({ value }) => value().trim() ? undefined : { kind: 'required', message: 'Enter a job title.' });
    required(path.departmentId, { message: 'Select a department.' });
    validate(path.departmentId, ({ value }) => this.departments().some(item => item.id === value()) ? undefined : { kind: 'unavailable', message: 'Select an available department.' });
    required(path.hireDate, { message: 'Enter a hire date.' });
    validate(path.hireDate, ({ value }) => /^\d{4}-\d{2}-\d{2}$/.test(value()) && value() <= new Date().toISOString().slice(0, 10)
      ? undefined : { kind: 'date', message: 'Enter a hire date that is not in the future (UTC).' });
    required(path.baseMonthlySalary, { message: 'Enter a base monthly salary.' });
    validate(path.baseMonthlySalary, ({ value }) => validMoney(value(), true) ? undefined : { kind: 'money', message: 'Enter a positive amount with at most two decimal places and 16 whole digits.' });
    validate(path.status, ({ value }) => ['Active', 'Inactive'].includes(value()) ? undefined : { kind: 'status', message: 'Select Active or Inactive.' });
    applyEach(path.payComponents, row => {
      required(row.payComponentTypeId, { message: 'Select a pay component type.' });
      validate(row.payComponentTypeId, ({ value }) => this.model().payComponents.filter(item => item.payComponentTypeId === value()).length > 1
        ? { kind: 'duplicate', message: 'Each type may appear only once.' } : undefined);
      required(row.amount, { message: 'Enter an amount.' });
      validate(row.amount, ({ value }) => validMoney(value()) ? undefined : { kind: 'money', message: 'Enter zero or a positive amount with at most two decimal places and 16 whole digits.' });
    });
  });
  protected readonly groups = computed(() => (['Allowance', 'Deduction'] as const).map(kind => ({
    kind, title: kind === 'Allowance' ? 'Allowances' : 'Deductions', types: this.types().filter(type => type.kind === kind),
    rows: this.model().payComponents.map((row, index) => ({ row, index })).filter(item => item.row.kind === kind),
  })));
  protected readonly errors = computed(() => {
    const errors: Record<string, string> = { ...this.serverErrors() };
    const fields = ['fullName', 'email', 'jobTitle', 'departmentId', 'hireDate', 'baseMonthlySalary', 'status'] as const;
    for (const key of fields) {
      const field = this.employeeForm[key]();
      if (this.submitted() || field.touched()) errors[key] ??= field.errors()[0]?.message ?? '';
    }
    for (let i = 0; i < this.model().payComponents.length; i++) {
      for (const key of ['payComponentTypeId', 'amount'] as const) {
        const field = this.employeeForm.payComponents[i][key]();
        if (this.submitted() || field.touched()) errors['payComponents[' + i + '].' + key] ??= field.errors()[0]?.message ?? '';
      }
    }
    return errors;
  });
  constructor() { this.loadCatalogs(); }
  protected loadCatalogs(): void {
    this.loadingSubscription?.unsubscribe();
    this.loadingSubscription = this.route.paramMap.pipe(switchMap(params => {
      const id = params.get('id') ?? undefined;
      this.editId.set(id); this.catalogState.set('loading'); this.saved.set(undefined);
      this.failure.set(''); this.serverErrors.set({}); this.submitted.set(false);
      return forkJoin({ departments: this.api.departments(), types: this.api.componentTypes(), employee: id ? this.api.detail(id) : of(undefined) }).pipe(
        catchError((error: unknown) => {
          this.catalogState.set(error instanceof HttpErrorResponse && error.status === 404 ? 'not-found' : 'failure');
          return EMPTY;
        }));
    }), takeUntilDestroyed(this.destroyRef)).subscribe({
      next: catalogs => {
        this.departments.set(catalogs.departments); this.types.set(catalogs.types);
        if (catalogs.employee) {
          const employee = catalogs.employee;
          this.model.set({ fullName: employee.fullName, email: employee.email, jobTitle: employee.jobTitle,
            departmentId: employee.departmentId, hireDate: employee.hireDate, baseMonthlySalary: employee.baseMonthlySalary,
            status: employee.status, payComponents: employee.payComponents.map(item => ({ payComponentTypeId: item.payComponentTypeId, amount: item.amount,
              kind: catalogs.types.find(type => type.id === item.payComponentTypeId)?.kind ?? item.kind })) });
        }
        this.catalogState.set('ready');
      },
    });
  }
  protected add(kind: PayComponentKind): void {
    this.model.update(model => ({ ...model, payComponents: [...model.payComponents, { payComponentTypeId: '', amount: '', kind }] }));
  }
  protected remove(index: number): void {
    const kind = this.model().payComponents[index].kind;
    const rowIndex = this.model().payComponents.slice(0, index).filter(row => row.kind === kind).length;
    this.serverErrors.set({});
    this.model.update(model => ({ ...model, payComponents: model.payComponents.filter((_, i) => i !== index) }));
    afterNextRender(() => {
      const rows = this.componentTypes().filter(ref => ref.nativeElement.dataset['kind'] === kind);
      const target = rows[Math.min(rowIndex, rows.length - 1)]
        ?? this.addButtons().find(ref => ref.nativeElement.dataset['kind'] === kind);
      target?.nativeElement.focus();
    }, { injector: this.injector });
  }
  protected save(event: Event): void {
    event.preventDefault();
    if (this.saving() || this.catalogState() !== 'ready') return;
    this.submitted.set(true); this.failure.set(''); this.serverErrors.set({});
    if (this.employeeForm().invalid()) {
      this.failure.set('Check the highlighted fields.'); this.heading().nativeElement.focus(); return;
    }
    const value = this.model();
    const request: EmployeeWrite = { ...value, fullName: value.fullName.trim(), email: value.email.trim(), jobTitle: value.jobTitle.trim(),
      payComponents: value.payComponents.map(row => ({ payComponentTypeId: row.payComponentTypeId, amount: row.amount })) };
    this.saving.set(true);
    const id = this.editId();
    const save = id ? this.api.update(id, request) : this.api.create(request);
    save.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: employee => { this.saving.set(false); this.saved.set(employee); this.heading().nativeElement.focus(); },
      error: (error: unknown) => {
        this.saving.set(false);
        const errors: Record<string, string> = {};
        if (error instanceof HttpErrorResponse && [400, 409].includes(error.status) && error.error && typeof error.error === 'object') {
          const problem = error.error as { errors?: Record<string, { description?: unknown }[]> };
          for (const [key, details] of Object.entries(problem.errors ?? {})) {
            if (Array.isArray(details) && typeof details[0]?.description === 'string') errors[key] = details[0].description;
          }
        }
        this.serverErrors.set(errors); this.failure.set(error instanceof HttpErrorResponse && error.status === 404
          ? 'Employee was not found. Your entered values have been kept.' : 'Employee could not be saved. Check the fields and try again.');
        this.heading().nativeElement.focus();
      },
    });
  }
}
