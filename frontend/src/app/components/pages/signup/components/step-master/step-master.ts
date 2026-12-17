import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { SignupService } from '../../../../../services/signup';
import { AuthApi } from '../../../../../core/api/auth-api';
import { MasterDto } from '../../../../../core/api/api.models';
import { toApiError } from '../../../../../core/api/api-error';

@Component({
  selector: 'app-step-master',
  standalone: true,
  templateUrl: './step-master.html',
  styleUrl: './step-master.css'
})
export class StepMaster implements OnInit {
  private readonly signupService = inject(SignupService);
  private readonly api = inject(AuthApi);

  readonly activeIndex = signal(0);
  readonly slideDirection = signal<'left' | 'right'>('right');

  /** Mestres cadastrados na API (seed com os 7 mestres do jogo). */
  readonly masters = signal<MasterDto[]>([]);
  readonly error = signal<string | null>(null);

  readonly currentMaster = computed<MasterDto | null>(() => this.masters()[this.activeIndex()] ?? null);

  ngOnInit(): void {
    this.api.masters().subscribe({
      next: masters => this.masters.set(masters),
      error: err => this.error.set(toApiError(err).message)
    });
  }

  previousMaster(): void {
    const count = this.masters().length;
    if (count === 0) return;
    this.slideDirection.set('left');
    this.activeIndex.set((this.activeIndex() - 1 + count) % count);
  }

  nextMaster(): void {
    const count = this.masters().length;
    if (count === 0) return;
    this.slideDirection.set('right');
    this.activeIndex.set((this.activeIndex() + 1) % count);
  }

  chooseMaster(): void {
    const master = this.currentMaster();
    if (!master) return;
    this.signupService.updateData({ masterId: master.id });
    this.signupService.goToNextStep();
  }
}
