import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';

export interface LineChartPoint {
  label: string;
  value: number;
}

interface ChartPointView {
  x: number;
  y: number;
  label: string;
  value: number;
}

@Component({
  selector: 'app-line-chart',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="chart-wrap" *ngIf="points && points.length; else empty">
      <svg [attr.viewBox]="'0 0 ' + width + ' ' + height" preserveAspectRatio="none" class="chart-svg" role="img" [attr.aria-label]="title">
        <defs>
          <linearGradient [attr.id]="gradientId" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" [attr.stop-color]="color" stop-opacity="0.25"></stop>
            <stop offset="100%" [attr.stop-color]="color" stop-opacity="0"></stop>
          </linearGradient>
        </defs>

        <!-- grid / min-max -->
        <line [attr.x1]="paddingLeft" [attr.y1]="paddingTop" [attr.x2]="width - paddingRight" [attr.y2]="paddingTop" class="grid-line" />
        <line [attr.x1]="paddingLeft" [attr.y1]="midY" [attr.x2]="width - paddingRight" [attr.y2]="midY" class="grid-line" />
        <line [attr.x1]="paddingLeft" [attr.y1]="baseY" [attr.x2]="width - paddingRight" [attr.y2]="baseY" class="grid-line" />

        <text [attr.x]="8" [attr.y]="paddingTop + 4" class="axis-label">{{ maxValue | number:'1.0-2' }}</text>
        <text [attr.x]="8" [attr.y]="midY + 4" class="axis-label">{{ midValue | number:'1.0-2' }}</text>
        <text [attr.x]="8" [attr.y]="baseY + 4" class="axis-label">{{ minValue | number:'1.0-2' }}</text>

        <polygon *ngIf="areaPoints" [attr.points]="areaPoints" [attr.fill]="'url(#' + gradientId + ')'" />
        <polyline *ngIf="polylinePoints" [attr.points]="polylinePoints" fill="none" [attr.stroke]="color" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" />

        <g *ngFor="let p of computedPoints; let i = index">
          <circle [attr.cx]="p.x" [attr.cy]="p.y" r="3.5" [attr.fill]="color" />
          <circle [attr.cx]="p.x" [attr.cy]="p.y" r="7" fill="transparent">
            <title>{{ p.label }}: {{ p.value | number:'1.2-2' }}</title>
          </circle>
        </g>

        <!-- x labels (first/middle/last) -->
        <ng-container *ngFor="let p of labelPoints">
          <text [attr.x]="p.x" [attr.y]="height - 6" text-anchor="middle" class="x-label">{{ p.label }}</text>
        </ng-container>
      </svg>
      <div class="chart-legend">
        <span class="legend-dot" [style.background]="color"></span>
        <span class="muted">{{ title }}</span>
        <span class="muted range">Min: {{ minValue | number:'1.2-2' }} · Max: {{ maxValue | number:'1.2-2' }}</span>
      </div>
    </div>
    <ng-template #empty>
      <div class="chart-empty muted">No data available for chart yet.</div>
    </ng-template>
  `,
  styles: [`
    .chart-wrap { width: 100%; }
    .chart-svg { width: 100%; height: 220px; display: block; }
    .grid-line { stroke: #e6ebf2; stroke-width: 1; stroke-dasharray: 4 4; }
    .axis-label { font-size: 11px; fill: #7a8798; font-family: inherit; }
    .x-label { font-size: 10px; fill: #7a8798; font-family: inherit; }
    .chart-legend { display: flex; align-items: center; gap: 8px; margin-top: 8px; font-size: 12px; flex-wrap: wrap; }
    .legend-dot { width: 10px; height: 10px; border-radius: 999px; display: inline-block; }
    .muted { color: #64748b; }
    .range { margin-left: auto; }
    .chart-empty { padding: 18px; border: 1px dashed #d7deea; border-radius: 10px; background: #fafbfd; font-size: 13px; }
    @media (max-width: 700px) { .chart-svg { height: 180px; } .range { margin-left: 0; width: 100%; } }
  `]
})
export class LineChartComponent {
  @Input() points: LineChartPoint[] = [];
  @Input() title = 'Chart';
  @Input() color = '#1f6feb';
  @Input() valueSuffix = '';

  readonly width = 700;
  readonly height = 240;
  readonly paddingLeft = 58;
  readonly paddingRight = 16;
  readonly paddingTop = 14;
  readonly paddingBottom = 28;

  private readonly uid = Math.random().toString(36).slice(2, 9);

  get gradientId(): string {
    return `lcg-${this.uid}`;
  }

  get computedPoints(): ChartPointView[] {
    const pts = this.points ?? [];
    if (!pts.length) return [];

    const values = pts.map(p => p.value);
    const min = Math.min(...values);
    const max = Math.max(...values);
    const span = max - min || 1;
    const innerW = this.width - this.paddingLeft - this.paddingRight;
    const innerH = this.baseY - this.paddingTop;

    return pts.map((p, i) => {
      const x = pts.length === 1
        ? this.paddingLeft + innerW / 2
        : this.paddingLeft + (i * innerW) / (pts.length - 1);
      const y = this.baseY - ((p.value - min) / span) * innerH;
      return { x, y, label: p.label, value: p.value };
    });
  }

  get polylinePoints(): string {
    return this.computedPoints.map(p => `${p.x},${p.y}`).join(' ');
  }

  get areaPoints(): string {
    const pts = this.computedPoints;
    if (!pts.length) return '';
    const first = pts[0];
    const last = pts[pts.length - 1];
    const coords = pts.map(p => `${p.x},${p.y}`).join(' ');
    return `${coords} ${last.x},${this.baseY} ${first.x},${this.baseY}`;
  }

  get baseY(): number {
    return this.height - this.paddingBottom;
  }

  get midY(): number {
    return this.paddingTop + (this.baseY - this.paddingTop) / 2;
  }

  get minValue(): number {
    const pts = this.points ?? [];
    return pts.length ? Math.min(...pts.map(p => p.value)) : 0;
  }

  get maxValue(): number {
    const pts = this.points ?? [];
    return pts.length ? Math.max(...pts.map(p => p.value)) : 0;
  }

  get midValue(): number {
    return (this.minValue + this.maxValue) / 2;
  }

  get labelPoints(): ChartPointView[] {
    const pts = this.computedPoints;
    if (pts.length <= 2) return pts;
    const mid = Math.floor((pts.length - 1) / 2);
    return [pts[0], pts[mid], pts[pts.length - 1]];
  }
}
