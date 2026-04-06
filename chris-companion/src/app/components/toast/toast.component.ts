import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-toast',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './toast.component.html',
  styleUrls: ['./toast.component.scss']
})
export class ToastComponent {
  message = '';
  type = 'success';
  visible = false;

  show(msg: string, t: string = 'success'): void {
    this.message = msg;
    this.type = t;
    this.visible = true;
    setTimeout(() => { this.visible = false; }, 3000);
  }
}
