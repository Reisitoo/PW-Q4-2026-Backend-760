import { AfterViewInit, Component, ElementRef, Input, OnChanges, OnDestroy, ViewChild } from '@angular/core';
import { Chart, registerables } from 'chart.js';

Chart.register(...registerables);

// Estilo general de las graficas
Chart.defaults.font.family = '"Times New Roman", Times, serif';
Chart.defaults.font.size = 13;
Chart.defaults.color = '#5C6675';

// Colores de las graficas
const MARINO = '#142F4F';
const VINO = '#8E3B46';
const LATON = '#B08D57';
const NARANJA = '#D97706';
const VERDE = '#16A34A';

// Colores de barras y lineas
const COLORES = [MARINO, VINO, LATON];

// Colores de la grafica circular segun el estado
const COLOR_ESTADO: Record<string, string> = {
  'No habilitados': MARINO,
  'Habilitados sin colocar': VINO,
  'En práctica': NARANJA,
  'Práctica finalizada': VERDE
};

// [COMO FUNCIONA] Muestra graficas de barras, circular y de lineas
@Component({
  selector: 'app-chart',
  standalone: true,
  // [LAYOUT: position]
  template: '<div class="chart-box"><canvas #canvas></canvas></div>'
})
export class ChartComponent implements AfterViewInit, OnChanges, OnDestroy {
  @Input() type: 'bar' | 'doughnut' | 'line' = 'bar';
  @Input() labels: string[] = [];
  @Input() datasets: { label: string; data: number[] }[] = [];
  @ViewChild('canvas') canvas!: ElementRef<HTMLCanvasElement>;
  private chart?: Chart;

  // Dibuja la grafica al mostrarse
  ngAfterViewInit() { this.dibujar(); }
  // Redibuja cuando cambian los datos
  ngOnChanges() { if (this.chart) this.dibujar(); }
  // Limpia la grafica al salir
  ngOnDestroy() { this.chart?.destroy(); }

  private dibujar() {
    this.chart?.destroy();
    const esCircular = this.type === 'doughnut';
    const esLinea = this.type === 'line';

    // Color de cada porcion
    const porcion = this.labels.map((l, i) => COLOR_ESTADO[l] ?? COLORES[i % COLORES.length]);

    this.chart = new Chart(this.canvas.nativeElement, {
      type: this.type,
      data: {
        labels: this.labels,
        datasets: this.datasets.map((d, i) => {
          const color = COLORES[i % COLORES.length];
          return {
            ...d,
            backgroundColor: esCircular ? porcion : color,
            borderColor: esCircular ? '#ffffff' : color,
            borderWidth: esCircular ? 3 : 2,
            tension: 0.3,
            pointRadius: esLinea ? 4 : undefined,
            pointBackgroundColor: esLinea ? color : undefined,
            maxBarThickness: 64
          };
        }) as any
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        cutout: esCircular ? '62%' : undefined,
        plugins: {
          legend: {
            position: 'bottom',
            labels: { boxWidth: 14, boxHeight: 14, padding: 16, usePointStyle: false }
          }
        },
        scales: esCircular ? {} : {
          x: { grid: { display: false } },
          y: { beginAtZero: true, grid: { color: '#E6E0D2' }, ticks: { precision: 0 } }
        }
      } as any
    });
  }
}