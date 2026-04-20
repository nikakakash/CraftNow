export interface CreateReviewRequest {
  rating: number;
  comment?: string;
  bookingId?: string;
  jobRequestId?: string;
}

export interface ReviewDto {
  id: string;
  reviewerName: string;
  rating: number;
  comment?: string;
  createdAt: string;
}
