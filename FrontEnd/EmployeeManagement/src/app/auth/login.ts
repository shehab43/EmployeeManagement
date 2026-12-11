import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { AuthService } from './auth';

@Component({ selector: 'app-login', templateUrl: './login.html', styleUrl: './login.css' })
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected submit(event: Event, email: string, password: string): void {
    event.preventDefault();
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.auth.login(email, password).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: response => {
        this.busy.set(false);
        const destination = response.role === 'HR' ? '/employees' : `/employees/${response.employeeId}/payslip`;
        void this.router.navigateByUrl(destination);
      },
      error: (failure: unknown) => {
        this.busy.set(false);
        this.error.set(failure instanceof HttpErrorResponse && failure.status === 401
          ? 'Invalid email or password.' : 'Login failed. Check your details and try again.');
      },
    });
  }
}
