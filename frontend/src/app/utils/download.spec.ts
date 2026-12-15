import { exportFileName, saveFile } from './download';

describe('download helpers', () => {
  it('names the file with the date', () => {
    expect(exportFileName('afiliaciones', new Date(2026, 11, 4))).toBe(
      'afiliaciones-2026-12-04.xlsx',
    );
  });

  it('saves the blob with a temporary link', () => {
    vi.useFakeTimers();
    const createObjectURL = vi.fn().mockReturnValue('blob:excel');
    const revokeObjectURL = vi.fn();
    vi.stubGlobal('URL', { ...URL, createObjectURL, revokeObjectURL });
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
    let clicked: HTMLAnchorElement | undefined;
    click.mockImplementation(function (this: HTMLAnchorElement) {
      clicked = this;
    });

    try {
      saveFile(new Blob(['x']), 'plantel-2026-12-04.xlsx');

      expect(clicked?.download).toBe('plantel-2026-12-04.xlsx');
      expect(clicked?.href).toBe('blob:excel');
      expect(clicked?.isConnected).toBe(false);
      expect(revokeObjectURL).not.toHaveBeenCalled();
      vi.runAllTimers();
      expect(revokeObjectURL).toHaveBeenCalledWith('blob:excel');
    } finally {
      click.mockRestore();
      vi.unstubAllGlobals();
      vi.useRealTimers();
    }
  });
});
