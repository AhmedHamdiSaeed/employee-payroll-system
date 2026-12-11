import { TestBed } from '@angular/core/testing';
import { PaginationBarComponent, buildPaginationItems } from './pagination-bar.component';

describe('PaginationBarComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PaginationBarComponent]
    }).compileComponents();
  });

  it('returns all pages when totalPages <= 11', () => {
    expect(buildPaginationItems(1, 0)).toEqual([]);
    expect(buildPaginationItems(1, 1)).toEqual([1]);
    expect(buildPaginationItems(1, 9)).toEqual([1, 2, 3, 4, 5, 6, 7, 8, 9]);
    expect(buildPaginationItems(5, 11)).toEqual([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]);
  });

  it('keeps pages 1..9 directly reachable near the start when totalPages > 11', () => {
    expect(buildPaginationItems(1, 125)).toEqual([1, 2, 3, 4, 5, 6, 7, 8, 9, 'ellipsis', 125]);
    expect(buildPaginationItems(9, 125)).toEqual([1, 'ellipsis', 6, 7, 8, 9, 10, 11, 12, 'ellipsis', 125]);
    expect(buildPaginationItems(123, 125)).toEqual([1, 'ellipsis', 117, 118, 119, 120, 121, 122, 123, 124, 125]);
  });

  it('renders clickable page number buttons including page 9 and emits pageChange on click', () => {
    const fixture = TestBed.createComponent(PaginationBarComponent);
    fixture.componentRef.setInput('pageNumber', 1);
    fixture.componentRef.setInput('pageSize', 8);
    fixture.componentRef.setInput('totalCount', 1000);
    fixture.componentRef.setInput('totalPages', 125);
    fixture.componentRef.setInput('hasPreviousPage', false);
    fixture.componentRef.setInput('hasNextPage', true);
    fixture.componentRef.setInput('itemCount', 8);
    fixture.detectChanges();

    const emitted: number[] = [];
    fixture.componentInstance.pageChange.subscribe((page) => emitted.push(page));

    const pageButtons = Array.from(
      fixture.nativeElement.querySelectorAll('.pagination-bar__page') as NodeListOf<HTMLButtonElement>
    );
    const labels = pageButtons.map((btn) => btn.textContent?.trim());
    expect(labels).toEqual(['1', '2', '3', '4', '5', '6', '7', '8', '9', '125']);

    const activeBtn = pageButtons.find((btn) => btn.getAttribute('aria-current') === 'page');
    expect(activeBtn?.textContent?.trim()).toBe('1');
    expect(activeBtn?.classList.contains('btn--primary')).toBeTrue();

    const page9Btn = pageButtons.find((btn) => btn.textContent?.trim() === '9');
    expect(page9Btn).toBeDefined();
    page9Btn!.click();

    expect(emitted).toEqual([9]);
  });
});
