import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { stubDialog } from '../../../../testing/dialog';
import { ApiError } from '../../../core/api/api-error';
import { ChannelsApi } from '../../data-access/channels-api';
import { WorkspaceModule } from '../../workspace-module';
import { MediaSettings } from './media-settings';

const CONTACT = { id: 'm1', name: 'Radio fictive', email: 'redaction@radio.test', version: 3 };

describe('MediaSettings', () => {
  beforeEach(stubDialog);

  async function open(contacts = [CONTACT]) {
    const api = {
      settings: vi.fn().mockResolvedValue({ message: null, contacts }),
      addContact: vi.fn().mockResolvedValue(undefined),
      updateContact: vi.fn().mockResolvedValue(undefined),
      removeContact: vi.fn().mockResolvedValue(undefined),
      saveMessage: vi.fn().mockResolvedValue(undefined),
    };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [provideRouter([]), { provide: ChannelsApi, useValue: api }],
    });
    const fixture = TestBed.createComponent(MediaSettings);
    const page = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const click = async (text: string, root: ParentNode = page) => {
      [...root.querySelectorAll('button')].find((b) => b.textContent.includes(text))!.click();
      await fixture.whenStable();
    };
    const fill = (id: string, value: string) => {
      const field = page.querySelector<HTMLInputElement>(`#${id}`)!;
      field.value = value;
      field.dispatchEvent(new Event('input'));
    };
    return { api, page, click, fill };
  }

  it('ajoute un média, et garde la saisie si son adresse est déjà prise', async () => {
    const { api, page, click, fill } = await open([]);
    expect(page.textContent).toContain("Aucun média pour l'instant.");
    await click('Ajouter un média');
    await click('Enregistrer', page.querySelector('.inset')!);
    expect(api.addContact).not.toHaveBeenCalled();

    fill('media-name', 'Radio fictive');
    fill('media-email', 'redaction@radio.test');
    api.addContact.mockRejectedValueOnce(new ApiError('media_contact.email_taken', 409));
    await click('Enregistrer', page.querySelector('.inset')!);
    expect(page.textContent).toContain('utilise déjà cette adresse');
    expect(page.querySelector<HTMLInputElement>('#media-name')!.value).toBe('Radio fictive');

    await click('Enregistrer', page.querySelector('.inset')!);
    expect(api.addContact).toHaveBeenLastCalledWith({
      name: 'Radio fictive',
      email: 'redaction@radio.test',
    });
    expect(page.querySelector('.inset')).toBeNull();
  });

  it('modifie avec la version lue, et supprime après confirmation', async () => {
    const { api, page, click, fill } = await open();
    await click('Modifier');
    fill('media-name', 'Radio');
    await click('Enregistrer', page.querySelector('.inset')!);
    expect(api.updateContact).toHaveBeenCalledExactlyOnceWith(
      'm1',
      { name: 'Radio', email: CONTACT.email },
      3,
    );

    await click('Supprimer');
    expect(api.removeContact).not.toHaveBeenCalled();
    await click('Supprimer le média');
    expect(api.removeContact).toHaveBeenCalledExactlyOnceWith('m1');
  });

  it('enregistre le message, vide pour revenir à celui fourni', async () => {
    const { api, page, click, fill } = await open();
    const form = page.querySelector('form.card')!;
    fill('media-message', ' Merci. ');
    await click('Enregistrer', form);
    fill('media-message', '  ');
    await click('Enregistrer', form);
    expect(api.saveMessage.mock.calls).toEqual([['Merci.'], [null]]);
  });
});
