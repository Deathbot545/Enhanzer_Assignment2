import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-erp-tabs',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './erp-tabs.component.html',
  styleUrl: './erp-tabs.component.scss'
})
export class ErpTabsComponent {
  @Input() tabs: string[] = [];
  @Input() activeTab = '';
  @Output() activeTabChange = new EventEmitter<string>();

  selectTab(tab: string): void {
    this.activeTabChange.emit(tab);
  }
}
