import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Observable, of, Subject, throwError } from 'rxjs';
import { exportFileName } from '../../utils/download';
import { ExportButton } from './export-button';

describe('ExportButton', () => {
  let open: ReturnType<typeof vi.fn>;
  let saved: { name: string; href: string }[];

  beforeEach(async () => {
    open = vi.fn();
    saved = [];
    vi.stubGlobal('URL', {
      ...URL,
      createObjectURL: vi.fn().mockReturnValue('blob:excel'),
      revokeObjectURL: vi.fn(),
    });
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      saved.push({ name: this.download, href: this.href });
    });
    await TestBed.configureTestingModule({
      imports: [ExportButton],
      providers: [{ provide: MatSnackBar, useValue: { open } }],
    }).compileComponents();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  function create(downloadFn: () => Observable<Blob>) {
    const fixture = TestBed.createComponent(ExportButton);
    fixture.componentRef.setInput('download', downloadFn);
    fixture.componentRef.setInput('fileName', 'afiliaciones');
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button')!;
    return { fixture, button };
  }

  it('downloads with the current filters and saves the file with the date', async () => {
    const downloadFn = vi.fn().mockReturnValue(of(new Blob(['x'])));
    const { fixture, button } = create(downloadFn);

    button.click();
    await fixture.whenStable();

    expect(downloadFn).toHaveBeenCalledOnce();
    expect(saved).toEqual([{ name: exportFileName('afiliaciones'), href: 'blob:excel' }]);
    expect(button.disabled).toBe(false);
    expect(button.textContent).toContain('Exportar a Excel');
  });

  it('is disabled while downloading', () => {
    const pending = new Subject<Blob>();
    const { fixture, button } = create(() => pending);

    button.click();
    fixture.detectChanges();

    expect(button.disabled).toBe(true);
    expect(button.getAttribute('aria-busy')).toBe('true');
    pending.error(new Error('cortado'));
    fixture.detectChanges();
    expect(button.disabled).toBe(false);
  });

  it('explains when the export fails', async () => {
    const { fixture, button } = create(() => throwError(() => new Error('500')));

    button.click();
    await fixture.whenStable();

    expect(open).toHaveBeenCalledWith('No se pudo exportar. Vuelve a intentarlo.', 'Cerrar', {
      duration: 6000,
    });
    expect(saved).toEqual([]);
  });
});
