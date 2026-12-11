import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { I18nService } from '../../core/services/i18n.service';

export type PaginationItem = number | 'ellipsis';

/**
 * Builds the sequence of clickable page numbers and ellipsis markers.
 * Keeps up to pages 1..9 directly reachable near the start so users can jump straight to page 9.
 */
export function buildPaginationItems(currentPage: number, totalPages: number): PaginationItem[] {
  if (totalPages < 1) {
    return [];
  }

  if (totalPages <= 11) {
    return Array.from({ length: totalPages }, (_, index) => index + 1);
  }

  const safeCurrent = Math.min(Math.max(1, currentPage), totalPages);

  if (safeCurrent <= 6) {
    return [1, 2, 3, 4, 5, 6, 7, 8, 9, 'ellipsis', totalPages];
  }

  if (safeCurrent >= totalPages - 5) {
    const start = totalPages - 8;
    return [
      1,
      'ellipsis',
      ...Array.from({ length: 9 }, (_, index) => start + index)
    ];
  }

  return [
    1,
    'ellipsis',
    safeCurrent - 3,
    safeCurrent - 2,
    safeCurrent - 1,
    safeCurrent,
    safeCurrent + 1,
    safeCurrent + 2,
    safeCurrent + 3,
    'ellipsis',
    totalPages
  ];
}

@Component({
  selector: 'app-pagination-bar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (totalCount() > 0 || pageNumber() > 1) {
      <footer class="pagination-bar">
        <p class="pagination-bar__meta">
          <strong>{{ itemCount() }}</strong> / <strong>{{ totalCount() }}</strong>
          ({{ pageNumber() }} / {{ totalPages() || 1 }})
        </p>

        <div class="pagination-bar__controls">
          @if (showPageSize()) {
            <select
              class="pagination-bar__size"
              [value]="pageSize()"
              [attr.aria-label]="i18n.t('common.perPage')"
              (change)="pageSizeChange.emit(+$any($event.target).value)">
              @for (opt of pageSizeOptions(); track opt) {
                <option [value]="opt">{{ opt }} / {{ i18n.t('common.perPageShort') }}</option>
              }
            </select>
          }

          <button
            type="button"
            class="btn btn--ghost btn--sm"
            [disabled]="!hasPreviousPage()"
            (click)="goToPage(pageNumber() - 1)">
            {{ i18n.t('common.previous') }}
          </button>

          @if (pageItems().length > 0) {
            <nav class="pagination-bar__pages" aria-label="Pagination">
              @for (item of pageItems(); track $index) {
                @if (item === 'ellipsis') {
                  <span class="pagination-bar__ellipsis" aria-hidden="true">&hellip;</span>
                } @else {
                  <button
                    type="button"
                    class="btn btn--sm pagination-bar__page"
                    [class.btn--primary]="item === pageNumber()"
                    [class.btn--ghost]="item !== pageNumber()"
                    [attr.aria-current]="item === pageNumber() ? 'page' : null"
                    (click)="goToPage(item)">
                    {{ item }}
                  </button>
                }
              }
            </nav>
          }

          <button
            type="button"
            class="btn btn--ghost btn--sm"
            [disabled]="!hasNextPage()"
            (click)="goToPage(pageNumber() + 1)">
            {{ i18n.t('common.next') }}
          </button>
        </div>
      </footer>
    }
  `,
  styles: [`
    .pagination-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 0.75rem;
      padding: 0.85rem 1rem 0.65rem;
      border-top: 1px solid var(--border-subtle);
      margin-top: 0.5rem;
    }

    .pagination-bar__meta {
      margin: 0;
      font-size: 0.82rem;
      color: var(--text-muted);
    }

    .pagination-bar__controls {
      display: inline-flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 0.45rem;
    }

    .pagination-bar__pages {
      display: inline-flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 0.25rem;
    }

    .pagination-bar__page {
      min-width: 2rem;
      padding-inline: 0.5rem;
    }

    .pagination-bar__ellipsis {
      padding: 0 0.25rem;
      font-size: 0.85rem;
      color: var(--text-muted);
      user-select: none;
    }

    .pagination-bar__size {
      padding: 0.3rem 0.5rem;
      border: 1px solid var(--border-strong);
      border-radius: var(--radius-sm);
      background: var(--bg-surface);
      color: var(--text-primary);
      font: inherit;
      font-size: 0.8rem;
    }
  `]
})
export class PaginationBarComponent {
  readonly i18n = inject(I18nService);

  readonly pageNumber = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly hasPreviousPage = input.required<boolean>();
  readonly hasNextPage = input.required<boolean>();
  readonly itemCount = input.required<number>();
  readonly showPageSize = input(true);
  readonly pageSizeOptions = input<number[]>([5, 10, 20, 50]);

  readonly pageItems = computed(() => buildPaginationItems(this.pageNumber(), this.totalPages()));

  readonly pageChange = output<number>();
  readonly pageSizeChange = output<number>();

  goToPage(page: number): void {
    const total = this.totalPages();
    if (page < 1 || (total > 0 && page > total) || page === this.pageNumber()) {
      return;
    }
    this.pageChange.emit(page);
  }
}
