import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { Alerts } from '../../../types/membership.type';
import { formatIsoDate, startOfToday, toIsoDate } from '../../../utils/dates';
import { describeAgeRange } from '../../../utils/sports';

/**
 * Avisos del panel: menores sin cuenta que cumplen (o ya cumplieron) 15 y las inscripciones cuya categoría no
 * corresponde a la edad deportiva del año que viene. Cada fila lleva al detalle de la afiliación, donde se resuelve.
 * Solo pinta las listas que tienen elementos.
 */
@Component({
  selector: 'app-dashboard-alerts',
  imports: [MatIconModule, RouterLink],
  template: `
    @if (error(); as error) {
      <p class="message">
        <mat-icon aria-hidden="true">error</mat-icon>
        {{ error }}
      </p>
    } @else if (alerts(); as alerts) {
      <div class="lists">
        @if (alerts.turningFifteenTotal > 0) {
          <div class="panel">
            <h3>Menores que cumplen 15</h3>
            <p class="intro">
              Necesitan su propia cuenta para seguir en el grupo: avisale al titular.
            </p>
            <ul>
              @for (minor of turningFifteen(); track minor.memberId) {
                <li>
                  <a [routerLink]="['/admin/memberships', minor.membershipId]">
                    {{ minor.firstName }} {{ minor.lastName }}
                  </a>
                  <span class="detail" [class.overdue]="minor.overdue">
                    {{ minor.overdue ? 'Cumplió 15 el' : 'Cumple 15 el' }}&nbsp;{{ minor.date }}
                  </span>
                  @if (minor.holderName) {
                    <span class="detail">
                      Titular: {{ minor.holderName }}
                      @if (minor.holderEmail) {
                        ({{ minor.holderEmail }})
                      }
                    </span>
                  }
                </li>
              }
            </ul>
            @if (alerts.turningFifteenTotal > alerts.turningFifteen.length) {
              <p class="more">
                y {{ alerts.turningFifteenTotal - alerts.turningFifteen.length }} más
              </p>
            }
          </div>
        }

        @if (alerts.categoryMismatchTotal > 0) {
          <div class="panel">
            <h3>Categorías para {{ alerts.categoryYear }}</h3>
            <p class="intro">
              Con la edad deportiva de {{ alerts.categoryYear }} ya no entran en su categoría
              actual.
            </p>
            <ul>
              @for (item of alerts.categoryMismatches; track item.enrollmentId) {
                <li>
                  <a [routerLink]="['/admin/memberships', item.membershipId]">
                    {{ item.firstName }} {{ item.lastName }}
                  </a>
                  <span class="detail">
                    {{ item.sportName }} · {{ item.categoryName }} ({{
                      describeAgeRange(item.minAge, item.maxAge)
                    }})
                  </span>
                  <span class="detail">
                    Edad deportiva en {{ alerts.categoryYear }}: {{ item.nextSportAge }} años
                  </span>
                </li>
              }
            </ul>
            @if (alerts.categoryMismatchTotal > alerts.categoryMismatches.length) {
              <p class="more">
                y {{ alerts.categoryMismatchTotal - alerts.categoryMismatches.length }} más
              </p>
            }
          </div>
        }
      </div>
    }
  `,
  styleUrl: './dashboard-alerts.scss',
})
export class DashboardAlerts {
  readonly alerts = input<Alerts | null>(null);
  readonly error = input<string | null>(null);

  protected readonly describeAgeRange = describeAgeRange;

  protected readonly turningFifteen = computed(() => {
    const today = toIsoDate(startOfToday());
    return (this.alerts()?.turningFifteen ?? []).map((minor) => ({
      ...minor,
      date: formatIsoDate(minor.turnsFifteenOn),
      // Las fechas yyyy-MM-dd se comparan bien como texto
      overdue: minor.turnsFifteenOn <= today,
    }));
  });
}
