import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AccordionSection } from './components/accordion-section/accordion-section';
import { AccountPanel } from './components/account-panel/account-panel';
import { AuthService } from '../../../../services/auth';

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [AccordionSection, AccountPanel],
  host: { id: 'settings' },
  templateUrl: './settings.html',
  styleUrl: './settings.css'
})
export class Settings {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  logout(): void {
    this.auth.logout();
    this.router.navigateByUrl('/login');
  }
}
