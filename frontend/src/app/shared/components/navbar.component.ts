import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, HostListener, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { I18nService } from '../../core/services/i18n.service';
import {
  HeaderNotificationItem,
  NotificationCenterService
} from '../../core/services/notification-center.service';
import { ChangePasswordModalComponent } from './change-password-modal.component';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [DatePipe, RouterLink, RouterLinkActive, ChangePasswordModalComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (authService.isAuthenticated()) {
      <header class="topbar">
        <div class="topbar__inner">
          <div class="topbar__brand-group">
            <a [routerLink]="authService.getDefaultRoute()" class="brand">
              <span class="brand__mark" aria-hidden="true">P</span>
              <span class="brand__text">
                <strong>{{ i18n.t('brand.name') }}</strong>
                <small>{{ i18n.t('brand.tagline') }}</small>
              </span>
            </a>

            <nav class="nav" aria-label="Primary navigation">
              @if (authService.isStaff()) {
                @if (authService.isHr()) {
                  <a routerLink="/employees" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.directory') }}
                  </a>
                  <a routerLink="/organization" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.organization') }}
                  </a>
                }
                @if (authService.isPayrollOperator()) {
                  <a routerLink="/import" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.import') }}
                  </a>
                  <a routerLink="/loans" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.loans') }}
                  </a>
                }
                @if (authService.isLeaveApprover()) {
                  <a routerLink="/leaves" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.leaves') }}
                  </a>
                }
                @if (authService.isHr()) {
                  <a routerLink="/assets-docs" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.assetsDocs') }}
                  </a>
                }
                @if (authService.isPayrollOperator() || authService.isPayrollApprover()) {
                  <a routerLink="/analytics" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.analytics') }}
                  </a>
                  <a routerLink="/payroll-runs" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.payrollRuns') }}
                  </a>
                }
                @if (authService.isHr()) {
                  <a routerLink="/settings" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.settings') }}
                  </a>
                }
              } @else {
                @if (authService.employeeId(); as empId) {
                  <a
                    [routerLink]="['/employees', empId, 'payslip']"
                    routerLinkActive="nav__link--active"
                    class="nav__link">
                    {{ i18n.t('nav.myPayslip') }}
                  </a>
                }
                <a routerLink="/leaves" routerLinkActive="nav__link--active" class="nav__link">
                  {{ i18n.t('nav.leaves') }}
                </a>
                <a routerLink="/loans" routerLinkActive="nav__link--active" class="nav__link">
                  {{ i18n.t('nav.loans') }}
                </a>
                <a routerLink="/assets-docs" routerLinkActive="nav__link--active" class="nav__link">
                  {{ i18n.t('nav.assetsDocs') }}
                </a>
              }
            </nav>
          </div>

          @if (authService.currentUser(); as user) {
            <div class="topbar__user">
              <button
                type="button"
                class="btn btn--ghost btn--sm lang-btn"
                (click)="i18n.toggleLanguage()">
                {{ i18n.t('nav.langSwitch') }}
              </button>

              <div class="notif-wrap" (click)="$event.stopPropagation()">
                <button
                  type="button"
                  class="notif-bell-btn"
                  [attr.aria-label]="i18n.t('nav.notifications')"
                  [attr.aria-expanded]="notificationsOpen()"
                  (click)="toggleNotifications()">
                  <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
                    <path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/>
                    <path d="M13.73 21a2 2 0 0 1-3.46 0"/>
                  </svg>
                  @if (notificationCenter.unreadCount() > 0) {
                    <span class="notif-badge">{{ notificationCenter.unreadCount() }}</span>
                  }
                </button>

                @if (notificationsOpen()) {
                  <section class="notif-popover" role="region" [attr.aria-label]="i18n.t('nav.notifications')">
                    <header class="notif-popover__header">
                      <strong>{{ i18n.t('nav.notifications') }}</strong>
                      @if (notificationCenter.unreadCount() > 0) {
                        <button type="button" class="notif-link-btn" (click)="notificationCenter.markAllRead()">
                          {{ i18n.t('nav.markAllRead') }}
                        </button>
                      }
                    </header>

                    @if (notificationCenter.notifications().length === 0) {
                      <p class="notif-empty">{{ i18n.t('nav.noNotifications') }}</p>
                    } @else {
                      <ul class="notif-list">
                        @for (item of notificationCenter.notifications(); track item.id) {
                          <li>
                            <button
                              type="button"
                              class="notif-item"
                              [class.notif-item--unread]="!item.isRead"
                              (click)="openNotification(item)">
                              <div class="notif-item__top">
                                <strong>{{ item.title }}</strong>
                                @if (!item.isRead) {
                                  <span class="notif-unread-dot" aria-hidden="true"></span>
                                }
                              </div>
                              <p>{{ item.message }}</p>
                              <small>{{ item.createdAtUtc | date:'short' }}</small>
                            </button>
                          </li>
                        }
                      </ul>
                    }
                  </section>
                }
              </div>

              <div class="user-chip">
                <span class="user-chip__name">{{ user.fullName }}</span>
                <span class="user-chip__role" [class.user-chip__role--hr]="user.role === 'HR'">
                  {{ user.role }}
                </span>
              </div>

              <button type="button" class="btn btn--ghost btn--sm" (click)="passwordModalOpen.set(true)">
                {{ i18n.t('nav.changePassword') }}
              </button>

              <button type="button" class="btn btn--ghost btn--sm" (click)="authService.logout()">
                {{ i18n.t('nav.signOut') }}
              </button>
            </div>
          }
        </div>
      </header>
    }

    @if (passwordModalOpen()) {
      <app-change-password-modal (closed)="passwordModalOpen.set(false)" />
    }
  `,
  styles: [`
    .topbar {
      background: var(--bg-surface);
      border-bottom: 1px solid var(--border-subtle);
      position: sticky;
      top: 0;
      z-index: 100;

      &__inner {
        max-width: 1280px;
        margin: 0 auto;
        padding: 0.75rem 1.5rem;
        display: flex;
        align-items: center;
        justify-content: space-between;
        flex-wrap: wrap;
        gap: 0.75rem;
      }

      &__brand-group {
        display: flex;
        align-items: center;
        flex-wrap: wrap;
        gap: 1.5rem;
      }

      &__user {
        display: flex;
        align-items: center;
        flex-wrap: wrap;
        gap: 0.55rem;
      }
    }

    .brand {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      text-decoration: none;
      color: var(--text-primary);

      &__mark {
        width: 2.25rem;
        height: 2.25rem;
        border-radius: var(--radius-md);
        background: linear-gradient(135deg, var(--accent-primary), var(--accent-secondary));
        color: #fff;
        display: grid;
        place-items: center;
        font-weight: 700;
        font-size: 1.05rem;
      }

      &__text {
        display: flex;
        flex-direction: column;
        line-height: 1.15;

        strong { font-size: 1rem; letter-spacing: -0.01em; }
        small { font-size: 0.72rem; color: var(--text-muted); }
      }
    }

    .nav {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 0.35rem;

      &__link {
        padding: 0.42rem 0.75rem;
        border-radius: var(--radius-sm);
        text-decoration: none;
        font-size: 0.85rem;
        font-weight: 500;
        color: var(--text-secondary);
        transition: background-color 0.15s ease, color 0.15s ease;

        &:hover {
          background: var(--bg-muted);
          color: var(--text-primary);
        }

        &--active {
          background: var(--accent-soft);
          color: var(--accent-primary);
          font-weight: 600;
        }
      }
    }

    .notif-wrap {
      position: relative;
    }

    .notif-bell-btn {
      position: relative;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 2rem;
      height: 2rem;
      border-radius: var(--radius-sm);
      border: 1px solid var(--border-subtle);
      background: var(--bg-canvas);
      color: var(--text-primary);
      cursor: pointer;
      transition: background-color 0.15s ease;

      &:hover {
        background: var(--bg-muted);
      }
    }

    .notif-badge {
      position: absolute;
      top: -5px;
      inset-inline-end: -5px;
      min-width: 1.05rem;
      height: 1.05rem;
      padding: 0 0.25rem;
      border-radius: 9999px;
      background: #dc2626;
      color: #ffffff;
      font-size: 0.65rem;
      font-weight: 700;
      display: grid;
      place-items: center;
      line-height: 1;
    }

    .notif-popover {
      position: absolute;
      top: calc(100% + 0.5rem);
      inset-inline-end: 0;
      width: min(22rem, calc(100vw - 2rem));
      max-height: 24rem;
      overflow-y: auto;
      background: var(--bg-surface);
      border: 1px solid var(--border-subtle);
      border-radius: var(--radius-md);
      box-shadow: 0 14px 32px rgba(15, 23, 42, 0.16);
      z-index: 250;

      &__header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        padding: 0.75rem 0.9rem;
        border-bottom: 1px solid var(--border-subtle);
        font-size: 0.875rem;
      }
    }

    .notif-link-btn {
      border: none;
      background: transparent;
      color: var(--accent-primary);
      font: inherit;
      font-size: 0.75rem;
      font-weight: 600;
      cursor: pointer;
    }

    .notif-empty {
      margin: 0;
      padding: 1.25rem 0.9rem;
      font-size: 0.82rem;
      color: var(--text-muted);
      text-align: center;
    }

    .notif-list {
      list-style: none;
      margin: 0;
      padding: 0;
    }

    .notif-item {
      display: block;
      width: 100%;
      text-align: start;
      border: none;
      border-bottom: 1px solid var(--border-subtle);
      background: transparent;
      padding: 0.7rem 0.9rem;
      cursor: pointer;
      font: inherit;

      &:hover {
        background: var(--bg-canvas);
      }

      &--unread {
        background: #f0f9ff;
      }

      &__top {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 0.5rem;
        strong { font-size: 0.82rem; color: var(--text-primary); }
      }

      p {
        margin: 0.25rem 0;
        font-size: 0.78rem;
        color: var(--text-secondary);
        line-height: 1.4;
      }

      small {
        font-size: 0.7rem;
        color: var(--text-muted);
      }
    }

    .notif-unread-dot {
      width: 0.5rem;
      height: 0.5rem;
      border-radius: 50%;
      background: #2563eb;
      flex-shrink: 0;
    }

    .user-chip {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-size: 0.85rem;

      &__name {
        color: var(--text-primary);
        font-weight: 500;
      }

      &__role {
        padding: 0.15rem 0.5rem;
        border-radius: 9999px;
        font-size: 0.7rem;
        font-weight: 700;
        letter-spacing: 0.04em;
        background: var(--bg-muted);
        color: var(--text-secondary);

        &--hr {
          background: var(--accent-soft);
          color: var(--accent-primary);
        }
      }
    }

    @media (max-width: 780px) {
      .topbar__inner { padding: 0.75rem 1rem; }
      .user-chip__name { display: none; }
      .brand__text small { display: none; }
    }

    @media print {
      .topbar { display: none; }
    }
  `]
})
export class NavbarComponent {
  readonly authService = inject(AuthService);
  readonly i18n = inject(I18nService);
  readonly notificationCenter = inject(NotificationCenterService);
  private readonly router = inject(Router);

  readonly passwordModalOpen = signal(false);
  readonly notificationsOpen = signal(false);

  @HostListener('document:click')
  closeOnOutsideClick(): void {
    this.notificationsOpen.set(false);
  }

  toggleNotifications(): void {
    const next = !this.notificationsOpen();
    this.notificationsOpen.set(next);
    if (next) {
      this.notificationCenter.refreshFromServer();
    }
  }

  openNotification(item: HeaderNotificationItem): void {
    this.notificationCenter.markRead(item.id);
    this.notificationsOpen.set(false);
    if (item.route) {
      void this.router.navigate([item.route]);
    }
  }
}
