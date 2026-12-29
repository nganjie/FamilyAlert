import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { optionsOf, REGIONS } from '../../../shared/establishment-labels';
import { SITUATION_LABELS } from '../../../shared/searches';
import { PersonForm, today } from './person-form';

/** Champs de la personne recherchée, au dépôt comme pour compléter. */
@Component({
  selector: 'fa-person-fields',
  standalone: false,
  template: `
    <div class="fields is-double" [formGroup]="form()">
      <fa-field for="full-name" label="Nom et prénoms" [control]="form().controls.full_name">
        <input id="full-name" formControlName="full_name" autocomplete="off" />
      </fa-field>
      <fa-field for="nickname" label="Surnom ou nom d'usage" [control]="form().controls.nickname">
        <input id="nickname" formControlName="nickname" autocomplete="off" />
      </fa-field>
      <fa-field for="sex" label="Sexe" [control]="form().controls.sex">
        <select id="sex" formControlName="sex">
          <option value="">Je ne sais pas</option>
          <option value="female">Femme</option>
          <option value="male">Homme</option>
        </select>
      </fa-field>
      <fa-field for="age" label="Âge, même approximatif" [control]="form().controls.age">
        <input id="age" type="number" inputmode="numeric" min="0" max="120" formControlName="age" />
      </fa-field>
      <fa-field
        for="last-news"
        label="Dernières nouvelles le"
        [control]="form().controls.last_news_date"
      >
        <input id="last-news" type="date" [max]="today" formControlName="last_news_date" />
      </fa-field>
      <fa-field for="origin" label="Village ou région d'origine" [control]="form().controls.origin">
        <input id="origin" formControlName="origin" autocomplete="off" />
      </fa-field>
      <fa-field for="last-city" label="Dernière ville connue" [control]="form().controls.last_city">
        <input id="last-city" formControlName="last_city" autocomplete="off" />
      </fa-field>
      <fa-field for="last-region" label="Région" [control]="form().controls.last_region">
        <select id="last-region" formControlName="last_region">
          <option value="">Je ne sais pas</option>
          @for (region of regions; track region.value) {
            <option [value]="region.value">{{ region.label }}</option>
          }
        </select>
      </fa-field>
      <fa-field
        class="is-wide"
        for="signs"
        label="Signes qui aident à la reconnaître"
        hint="Vêtements, cicatrice, tatouage, handicap visible. Aucune information médicale."
        [control]="form().controls.descriptive_signs"
      >
        <textarea id="signs" formControlName="descriptive_signs" rows="3"></textarea>
      </fa-field>
      <fieldset class="is-wide">
        <legend>La personne est</legend>
        <div class="chips">
          @for (option of situations; track option.value) {
            <label>
              <input type="radio" formControlName="situation" [value]="option.value" />{{
                option.label
              }}
            </label>
          }
        </div>
      </fieldset>
    </div>
  `,
  styles: `
    legend {
      margin-bottom: 8px;
      font-weight: 600;
    }

    .chips {
      flex-wrap: wrap;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PersonFields {
  readonly form = input.required<PersonForm>();

  protected readonly today = today();
  protected readonly regions = optionsOf(REGIONS);
  protected readonly situations = optionsOf(SITUATION_LABELS);
}
