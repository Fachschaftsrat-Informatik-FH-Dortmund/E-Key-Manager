import {Component, inject, TemplateRef, ChangeDetectionStrategy} from '@angular/core';
import {NgbModal} from "@ng-bootstrap/ng-bootstrap";
import { FormControl, FormGroup, Validators, FormsModule, ReactiveFormsModule } from "@angular/forms";
import { HttpClient } from "@angular/common/http";
import { MeldungenService } from '../../meldungen/meldungen.service';
import {environment} from "../../../environments/environment";

@Component({
    selector: 'app-entsperr-ekey-modal',
    templateUrl: './entsperr-ekey-modal.component.html',
    styleUrl: './entsperr-ekey-modal.component.css',
    changeDetection: ChangeDetectionStrategy.Eager,
    imports: [FormsModule, ReactiveFormsModule]
})
export class EntsperrEkeyModalComponent {
  private modalService = inject(NgbModal);
  constructor(private http: HttpClient, private meldungen: MeldungenService) {
  }

  ekey = new FormGroup({
    ekeyid: new FormControl<string>('', [
      Validators.required,
      Validators.pattern('(.{9}|\\d{5},)*.{9}|\\d{5}')
    ]),
    notiz: new FormControl<string>(''),
  });


  saveEkey(): void {
    let ids:string[]=this.ekey.value.ekeyid?.split(',') ??[""];
    ids.forEach((id)=>{

      this.ekey.patchValue({ekeyid: id,notiz: this.ekey.value.notiz});
      this.http.post(environment.REST_URL+"/ekeys/entsperren",this.ekey.getRawValue() , {observe: 'response'}).subscribe({
        error: info => {

          if (info.status == 200) {
            this.meldungen.erfolg("Id: " + id, 'Erfolgreich entsperrt');
          }else {
            this.meldungen.fehler(info.error, 'Entsperr-Fehler bei ' + id);
          }
        }
      })
    })

    this.ekey.reset();
    this.modalService.dismissAll();
  }


  open(content: TemplateRef<any>) {
    this.modalService.open(content, { ariaLabelledBy: 'modal-basic-title' })
  }
}
