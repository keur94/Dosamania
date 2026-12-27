import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  NgZone,
  OnDestroy,
  ViewChild,
  computed,
  effect,
  inject,
  input,
  signal
} from '@angular/core';

export type DosaInteractionState = 'idle' | 'typing' | 'password' | 'loading' | 'error';

interface SteamPuff {
  x: number;
  y: number;
  vx: number;
  vy: number;
  r: number;
  life: number;
  maxLife: number;
  onSambar: boolean;
}

interface Spark {
  x: number;
  y: number;
  r: number;
  speed: number;
  drift: number;
  alpha: number;
  phase: number;
}

@Component({
  selector: 'app-dosa-scene',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dosa-scene.component.html',
  styleUrl: './dosa-scene.component.css'
})
export class DosaSceneComponent implements AfterViewInit, OnDestroy {
  private readonly ngZone = inject(NgZone);

  readonly interactionState = input<DosaInteractionState>('idle');

  @ViewChild('steamCanvas', { static: true })
  private steamCanvasRef!: ElementRef<HTMLCanvasElement>;

  /**
   * 1 = Zoom-in plain crispy dosa
   * 2 = Shredded cheese rain & start melting
   * 3 = Creamy mayo drizzle wipe & butter garnish
   * 4 = Complete interactive 3D-tilt showcase
   */
  readonly phase = signal<1 | 2 | 3 | 4>(1);
  readonly errorShake = signal(false);

  private readonly tiltX = signal(0);
  private readonly tiltY = signal(0);
  private readonly sheenX = signal(50);
  private readonly sheenY = signal(45);

  readonly progressPercent = computed(() => {
    switch (this.phase()) {
      case 1:
        return 28;
      case 2:
        return 62;
      case 3:
        return 92;
      default:
        return 100;
    }
  });

  readonly parallaxTransform = computed(() => {
    const state = this.interactionState();
    // Always keep a generous bleed scale (>= 1.12) so 3D tilt never reveals black edges
    const scale = state === 'typing' ? 1.14 : state === 'loading' ? 1.16 : 1.12;
    const rx = this.tiltY() * 2.6;
    const ry = this.tiltX() * -3.2;
    const tx = this.tiltX() * -12;
    const ty = this.tiltY() * -9;
    return `translate3d(${tx.toFixed(1)}px, ${ty.toFixed(1)}px, 0) rotateX(${rx.toFixed(2)}deg) rotateY(${ry.toFixed(2)}deg) scale(${scale})`;
  });

  readonly stageFilter = computed(() => {
    const state = this.interactionState();
    if (state === 'password') return 'brightness(0.84) saturate(1.12)';
    if (state === 'loading') return 'brightness(1.08) saturate(1.18)';
    return 'brightness(1) saturate(1.06)';
  });

  readonly sheenGradient = computed(() => {
    return `radial-gradient(circle at ${this.sheenX()}% ${this.sheenY()}%, rgba(255,244,210,0.42) 0%, rgba(255,244,210,0.12) 28%, transparent 60%)`;
  });

  private timers: number[] = [];
  private rafId: number | null = null;
  private resizeObserver?: ResizeObserver;
  private onPointerMove?: (e: PointerEvent) => void;
  private onVisibilityChange?: () => void;
  private destroyed = false;

  constructor() {
    effect(() => {
      if (this.interactionState() === 'error') {
        this.errorShake.set(false);
        requestAnimationFrame(() => {
          this.errorShake.set(true);
          const id = window.setTimeout(() => this.errorShake.set(false), 480);
          this.timers.push(id);
        });
      }
    });
  }

  ngAfterViewInit(): void {
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (reducedMotion) {
      this.phase.set(4);
      return;
    }

    this.startSequence();

    this.ngZone.runOutsideAngular(() => {
      this.onPointerMove = (e: PointerEvent) => {
        const nx = Math.max(-1, Math.min(1, (e.clientX / window.innerWidth) * 2 - 1));
        const ny = Math.max(-1, Math.min(1, (e.clientY / window.innerHeight) * 2 - 1));
        this.tiltX.set(nx);
        this.tiltY.set(ny);
        this.sheenX.set(50 + nx * 28);
        this.sheenY.set(46 + ny * 26);
      };
      window.addEventListener('pointermove', this.onPointerMove, { passive: true });
      this.initSteamCanvas();
    });
  }

  ngOnDestroy(): void {
    this.destroyed = true;
    this.clearTimers();
    if (this.rafId !== null) {
      cancelAnimationFrame(this.rafId);
      this.rafId = null;
    }
    this.resizeObserver?.disconnect();
    if (this.onPointerMove) {
      window.removeEventListener('pointermove', this.onPointerMove);
    }
    if (this.onVisibilityChange) {
      document.removeEventListener('visibilitychange', this.onVisibilityChange);
    }
  }

  replaySequence(): void {
    this.clearTimers();
    this.phase.set(1);
    this.startSequence();
  }

  private clearTimers(): void {
    for (const id of this.timers) {
      window.clearTimeout(id);
    }
    this.timers = [];
  }

  private startSequence(): void {
    this.timers.push(
      window.setTimeout(() => this.phase.set(2), 1150),
      window.setTimeout(() => this.phase.set(3), 2450),
      window.setTimeout(() => this.phase.set(4), 3900)
    );
  }

  /** Lightweight 2D canvas for soft rising real steam & golden kitchen embers */
  private initSteamCanvas(): void {
    const canvas = this.steamCanvasRef.nativeElement;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    let width = 1;
    let height = 1;

    const resize = () => {
      const rect = canvas.getBoundingClientRect();
      width = Math.max(rect.width, 1);
      height = Math.max(rect.height, 1);
      const dpr = Math.min(window.devicePixelRatio || 1, 1.5);
      canvas.width = Math.floor(width * dpr);
      canvas.height = Math.floor(height * dpr);
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    };
    resize();

    this.resizeObserver = new ResizeObserver(resize);
    this.resizeObserver.observe(canvas);

    const puffs: SteamPuff[] = [];
    const spawnPuff = (onSambar: boolean): SteamPuff => {
      const baseX = onSambar ? width * (0.74 + Math.random() * 0.08) : width * (0.34 + Math.random() * 0.28);
      const baseY = onSambar ? height * 0.56 : height * 0.44;
      return {
        x: baseX,
        y: baseY,
        vx: (Math.random() - 0.5) * 14,
        vy: -(24 + Math.random() * 24),
        r: 22 + Math.random() * 34,
        life: Math.random() * 2.5,
        maxLife: 2.6 + Math.random() * 2.2,
        onSambar
      };
    };

    for (let i = 0; i < 16; i++) {
      puffs.push(spawnPuff(i >= 11));
    }

    const sparks: Spark[] = [];
    for (let i = 0; i < 20; i++) {
      sparks.push({
        x: Math.random(),
        y: Math.random(),
        r: 1.2 + Math.random() * 2.2,
        speed: 0.025 + Math.random() * 0.04,
        drift: 0.01 + Math.random() * 0.015,
        alpha: 0.2 + Math.random() * 0.4,
        phase: Math.random() * Math.PI * 2
      });
    }

    let isVisible = !document.hidden;
    let last = performance.now();
    let elapsed = 0;

    const tick = (now: number) => {
      if (this.destroyed || !isVisible) return;
      const dt = Math.min((now - last) / 1000, 0.05);
      last = now;
      elapsed += dt;

      ctx.clearRect(0, 0, width, height);

      // Soft rising steam wisps
      const boost = this.interactionState() === 'loading' ? 1.65 : 1.0;
      for (let i = 0; i < puffs.length; i++) {
        const p = puffs[i];
        p.life += dt * boost;
        if (p.life >= p.maxLife) {
          puffs[i] = spawnPuff(p.onSambar);
          continue;
        }
        const t = p.life / p.maxLife;
        p.x += (p.vx + Math.sin(elapsed * 1.1 + i) * 10) * dt;
        p.y += p.vy * dt * boost;
        const radius = p.r * (0.6 + t * 1.45);
        const alpha = Math.sin(t * Math.PI) * (p.onSambar ? 0.16 : 0.13);

        const grad = ctx.createRadialGradient(p.x, p.y, 0, p.x, p.y, radius);
        grad.addColorStop(0, `rgba(255, 250, 240, ${alpha.toFixed(3)})`);
        grad.addColorStop(0.55, `rgba(255, 248, 230, ${(alpha * 0.4).toFixed(3)})`);
        grad.addColorStop(1, 'rgba(255, 248, 230, 0)');
        ctx.fillStyle = grad;
        ctx.beginPath();
        ctx.arc(p.x, p.y, radius, 0, Math.PI * 2);
        ctx.fill();
      }

      // Warm floating spice/bokeh sparkles
      for (const s of sparks) {
        s.y -= s.speed * dt;
        if (s.y < -0.05) {
          s.y = 1.05;
          s.x = Math.random();
        }
        const sx = (s.x + Math.sin(elapsed * 0.8 + s.phase) * s.drift) * width;
        const sy = s.y * height;
        const pulse = 0.55 + 0.45 * Math.sin(elapsed * 2.2 + s.phase);
        ctx.fillStyle = `rgba(253, 224, 71, ${(s.alpha * pulse).toFixed(3)})`;
        ctx.beginPath();
        ctx.arc(sx, sy, s.r, 0, Math.PI * 2);
        ctx.fill();
      }

      this.rafId = requestAnimationFrame(tick);
    };

    this.onVisibilityChange = () => {
      isVisible = !document.hidden;
      if (isVisible && !this.destroyed) {
        last = performance.now();
        this.rafId = requestAnimationFrame(tick);
      } else if (!isVisible && this.rafId !== null) {
        cancelAnimationFrame(this.rafId);
        this.rafId = null;
      }
    };
    document.addEventListener('visibilitychange', this.onVisibilityChange);
    this.rafId = requestAnimationFrame(tick);
  }
}
