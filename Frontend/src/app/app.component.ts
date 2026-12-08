import { Component, inject, OnInit } from '@angular/core';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { AggregationPanelComponent } from './components/aggregation-panel/aggregation-panel.component';
import { RequestsListComponent } from './components/requests-list/requests-list.component';
import { DEFAULT_LANGUAGE, SUPPORTED_LANGUAGES } from './core';
import { CurrentUserService } from './services/current-user.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [TranslateModule, AggregationPanelComponent, RequestsListComponent],
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.scss']
})
export class AppComponent implements OnInit {
  private readonly translate = inject(TranslateService);
  readonly currentUser = inject(CurrentUserService);

  ngOnInit(): void {
    this.translate.addLangs([...SUPPORTED_LANGUAGES]);
    this.translate.setDefaultLang(DEFAULT_LANGUAGE);
    this.translate.use(DEFAULT_LANGUAGE);
  }
}
