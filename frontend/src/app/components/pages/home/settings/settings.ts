import { Component } from '@angular/core';
import { AccordionSection } from './components/accordion-section/accordion-section';
import { AccountPanel } from './components/account-panel/account-panel';

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [AccordionSection, AccountPanel],
  host: { id: 'settings' },
  templateUrl: './settings.html',
  styleUrl: './settings.css'
})
export class Settings {}
