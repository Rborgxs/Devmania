import { Component } from '@angular/core';
import { AvatarPreview } from './avatar-preview/avatar-preview';

@Component({
  selector: 'app-avatar-editor',
  standalone: true,
  imports: [AvatarPreview],
  host: { id: 'avatar-editor' },
  templateUrl: './avatar-editor.html',
  styleUrl: './avatar-editor.css'
})
export class AvatarEditor {}
