import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';

import { BookRecommendationsComponent } from './book-recommendations';
import { BookService } from '../../services/book.service';
import { AuthService } from '../../services/auth.service';
import { ConfigService } from '../../config.service';

describe('BookRecommendationsComponent', () => {
  let component: BookRecommendationsComponent;
  let fixture: ComponentFixture<BookRecommendationsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        BookRecommendationsComponent,
        HttpClientTestingModule
      ],
      providers: [
        BookService,
        AuthService,
        ConfigService
      ]
    })
    .compileComponents();

    fixture = TestBed.createComponent(BookRecommendationsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
