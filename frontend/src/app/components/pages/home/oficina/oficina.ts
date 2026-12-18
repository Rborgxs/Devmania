import { Component, inject } from '@angular/core';
import { OficinaTabs } from './components/oficina-tabs/oficina-tabs';
import { AvatarEditor } from './components/avatar-editor/avatar-editor';
import { Shop } from './components/shop/shop';
import { Inventory } from './components/inventory/inventory';
import { OficinaStateService, OficinaTab } from '../../../../services/oficina-state';

@Component({
  selector: 'app-oficina',
  standalone: true,
  imports: [OficinaTabs, AvatarEditor, Shop, Inventory],
  host: { id: 'oficina' },
  templateUrl: './oficina.html',
  styleUrl: './oficina.css'
})
export class Oficina {
  private readonly oficinaState = inject(OficinaStateService);

  activeTab = this.oficinaState.activeTab;

  setTab(tab: OficinaTab): void {
    this.oficinaState.setActiveTab(tab);
  }
}