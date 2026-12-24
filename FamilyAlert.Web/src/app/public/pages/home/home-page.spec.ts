import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PublicModule } from '../../public-module';
import { PublicHomePage } from './home-page';

describe('PublicHomePage', () => {
  let fixture: ComponentFixture<PublicHomePage>;
  let http: HttpTestingController;

  const text = () => (fixture.nativeElement as HTMLElement).textContent;
  const button = () => (fixture.nativeElement as HTMLElement).querySelector('button');
  const healthy = { success: true, error_code: null, data: { status: 'healthy', database: true } };

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [PublicModule],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(PublicHomePage);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('affiche la vérification, puis la disponibilité', async () => {
    expect(text()).toContain('Vérification du service');

    http.expectOne('/api/health').flush(healthy);
    await fixture.whenStable();

    expect(text()).toContain('Le service est disponible.');
    expect(button()).toBeNull();
  });

  it("affiche l'erreur et relance l'appel avec « Réessayer »", async () => {
    http
      .expectOne('/api/health')
      .flush({ success: false }, { status: 503, statusText: 'Service Unavailable' });
    await fixture.whenStable();
    expect(text()).toContain('Le service ne répond pas.');

    button()?.click();
    await fixture.whenStable();
    expect(text()).toContain('Vérification du service');

    http.expectOne('/api/health').flush(healthy);
    await fixture.whenStable();
    expect(text()).toContain('Le service est disponible.');
  });
});
