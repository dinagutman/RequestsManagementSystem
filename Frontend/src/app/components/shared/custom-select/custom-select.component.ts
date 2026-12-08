import { Component, input, output, signal, ElementRef, HostListener, inject } from '@angular/core';
import { CommonModule } from '@angular/common';

export interface SelectOption {
  value: string;
  label: string;
}

@Component({
  selector: 'app-custom-select',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './custom-select.component.html',
  styleUrls: ['./custom-select.component.scss']
})
export class CustomSelectComponent {
  private elementRef = inject(ElementRef);

  options = input.required<SelectOption[]>();
  value = input<string | null>(null);
  placeholder = input<string>('בחר...');
  
  valueChange = output<string>();

  isOpen = signal(false);

  get selectedOption(): SelectOption | undefined {
    const currentValue = this.value();
    return this.options().find(opt => opt.value === currentValue || (opt.value === '' && !currentValue));
  }

  get displayText(): string {
    const selected = this.selectedOption;
    if (selected) {
      return selected.label;
    }
    return this.placeholder();
  }

  toggle(): void {
    this.isOpen.update(v => !v);
  }

  select(option: SelectOption): void {
    this.valueChange.emit(option.value);
    this.isOpen.set(false);
  }

  @HostListener('document:click', ['$event'])
  onClickOutside(event: Event): void {
    if (!this.elementRef.nativeElement.contains(event.target)) {
      this.isOpen.set(false);
    }
  }
}
