import { Component, ChangeDetectionStrategy } from '@angular/core';
import { HttpClient } from "@angular/common/http";

@Component({
    selector: 'app-root',
    templateUrl: './app.component.html',
    styleUrl: './app.component.css',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class AppComponent {
  title = 'e-key-manager';


  constructor(private http: HttpClient) { }



}
