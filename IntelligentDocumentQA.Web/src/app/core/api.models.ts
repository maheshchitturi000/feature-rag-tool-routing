export interface AuthUser {
  userId: string;
  email: string;
  fullName: string;
}

export interface AuthResponse {
  accessToken: string;
  tokenType: string;
  expiresAt: string;
  user: AuthUser;
}

export interface DocumentItem {
  documentId: string;
  documentName: string;
  processingStatus: string;
  uploadedDate: string;
  errorMessage?: string | null;
}

export interface SourceReference {
  documentName: string;
  pageNumber: number | null;
  excerpt: string;
}

export interface ChatMessage {
  role: 'user' | 'assistant';
  text: string;
  sources?: SourceReference[];
  /** Set while the answer is still being written. */
  streaming?: boolean;
}

export interface ConversationSummary {
  conversationId: string;
  conversationTitle: string;
  createdDate: string;
}

export interface ConversationSearchResult extends ConversationSummary {
  snippet: string;
}

export interface StoredChatMessage {
  question: string;
  answer: string;
  sourcesJson?: string | null;
}

export type AnswerEvent =
  | { type: 'status' | 'delta' | 'error'; text: string }
  | { type: 'done'; result: AnswerResponse };

export interface AnswerResponse {
  answer: string;
  sources: SourceReference[];
  conversationId: string;
}
