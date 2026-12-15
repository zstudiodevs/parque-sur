import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { By } from '@angular/platform-browser';
import { ExportButton } from '../../../components/export-button/export-button';
import { of } from 'rxjs';
import { EnrollmentsService } from '../../../services/enrollments.service';
import { SportsService } from '../../../services/sports.service';
import { EnrollmentsList } from './enrollments-list';

/** La descarga que el botón "Exportar a Excel" haría con los filtros actuales. */
function exportDownload(fixture: { debugElement: import('@angular/core').DebugElement }) {
  const button = fixture.debugElement.query(By.directive(ExportButton));
  return (button.componentInstance as ExportButton).download()();
}

describe('EnrollmentsList', () => {
  let search: ReturnType<typeof vi.fn>;
  let exportFn: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    search = vi.fn().mockReturnValue(of({ items: [], total: 0, page: 1, pageSize: 20 }));
    exportFn = vi.fn().mockReturnValue(of(new Blob()));
    await TestBed.configureTestingModule({
      imports: [EnrollmentsList],
      providers: [
        provideRouter([]),
        { provide: EnrollmentsService, useValue: { search, export: exportFn } },
        { provide: SportsService, useValue: { getSports: vi.fn().mockReturnValue(of([])) } },
      ],
    }).compileComponents();
  });

  it('starts on the pending view of every sport by default', async () => {
    const fixture = TestBed.createComponent(EnrollmentsList);
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Pending', sportId: null }),
    );
  });

  it('applies the filters from the query params', async () => {
    const fixture = TestBed.createComponent(EnrollmentsList);
    fixture.componentRef.setInput('view', 'all');
    fixture.componentRef.setInput('status', 'Active');
    fixture.componentRef.setInput('sportId', 's1');
    await fixture.whenStable();

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Active', sportId: 's1' }),
    );
  });

  it('exports with the filters applied', async () => {
    const fixture = TestBed.createComponent(EnrollmentsList);
    fixture.componentRef.setInput('view', 'all');
    fixture.componentRef.setInput('status', 'Active');
    await fixture.whenStable();

    exportDownload(fixture).subscribe();

    expect(exportFn).toHaveBeenCalledWith({ status: 'Active', sportId: null });
  });
});
