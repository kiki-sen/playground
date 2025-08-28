import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BookService } from '../../services/book.service';
import { 
  BookRecommendation, 
  BookRecommendationRequest, 
  RecommendationsResult,
  ReadingStatus
} from '../../models/book.models';

@Component({
  selector: 'app-book-recommendations',
  imports: [CommonModule, FormsModule],
  templateUrl: './book-recommendations.html',
  styleUrl: './book-recommendations.css'
})
export class BookRecommendationsComponent implements OnInit {
  recommendations: BookRecommendation[] = [];
  isLoading = false;
  errorMessage = '';
  additionalPreferences = '';
  maxRecommendations = 5;
  lastRequestId = '';
  generatedAt = '';

  constructor(private bookService: BookService) {}

  ngOnInit() {
    this.loadRecommendations();
  }

  loadRecommendations() {
    this.isLoading = true;
    this.errorMessage = '';
    
    const request: BookRecommendationRequest = {
      maxRecommendations: this.maxRecommendations,
      additionalPreferences: this.additionalPreferences || undefined
    };

    this.bookService.getRecommendations(request).subscribe({
      next: (result: RecommendationsResult) => {
        this.recommendations = result.recommendations;
        this.lastRequestId = result.requestId;
        this.generatedAt = result.generatedAt;
        this.isLoading = false;
      },
      error: (error) => {
        console.error('Error loading recommendations:', error);
        if (error.error?.message) {
          this.errorMessage = error.error.message;
        } else {
          this.errorMessage = 'Failed to load recommendations. Please try again.';
        }
        this.isLoading = false;
      }
    });
  }

  onGetRecommendations() {
    this.loadRecommendations();
  }

  addToLibrary(recommendation: BookRecommendation) {
    if (recommendation.isInDatabase && recommendation.databaseBookId) {
      // Add existing book to user's library
      this.bookService.addBookToLibrary({
        bookId: recommendation.databaseBookId,
        readingStatus: ReadingStatus.ToRead
      }).subscribe({
        next: () => {
          console.log('Book added to library successfully');
        },
        error: (error) => {
          console.error('Error adding book to library:', error);
        }
      });
    } else {
      // For now, just show a message that the book would need to be added to the database first
      alert(`"${recommendation.title}" is not in the database yet. You would need to add it manually first.`);
    }
  }
}
