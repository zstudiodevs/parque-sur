import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { ClubLogo } from '../../components/club-logo/club-logo';
import { AuthStore } from '../../stores/auth.store';

/** Datos de contacto del responsable de los datos (el club). */
export const CLUB_CONTACT = {
  name: 'Club Parque Sur',
  cuit: '30-65013355-9',
  email: 'Clubparquesur@yahoo.com.ar',
  phone: '3442-670201',
  phoneHref: 'tel:+543442670201',
} as const;

/**
 * Política de privacidad y términos de uso (Ley 25.326). Pública: se ve con o sin sesión y la enlaza el registro,
 * que exige aceptarla. Si cambia el texto, actualizar `updatedOn`.
 */
@Component({
  selector: 'app-privacy',
  imports: [ClubLogo, RouterLink, MatButtonModule, MatIconModule],
  templateUrl: './privacy.html',
  styleUrl: './privacy.scss',
})
export class Privacy {
  protected readonly isAuthenticated = inject(AuthStore).isAuthenticated;
  protected readonly contact = CLUB_CONTACT;
  protected readonly updatedOn = '3 de diciembre de 2026';
}
