import { startOfToday, toIsoDate } from './dates';

/** Nombre del archivo exportado con la fecha de hoy: `afiliaciones-2026-12-14.xlsx`. */
export function exportFileName(base: string, today = startOfToday()): string {
  return `${base}-${toIsoDate(today)}.xlsx`;
}

/**
 * Guarda el archivo descargado con un enlace temporal. El nombre lo pone el frontend: así no hace falta exponer
 * `Content-Disposition` por CORS cuando la API está en otro dominio (Render).
 */
export function saveFile(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.style.display = 'none';
  document.body.appendChild(link);
  link.click();
  link.remove();
  // Después del clic: algunos navegadores leen la URL en forma asíncrona
  setTimeout(() => URL.revokeObjectURL(url));
}
