import axios from 'axios';

const baseURL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:8080';

export const apiClient = axios.create({
  baseURL,
  headers: {
    'Content-Type': 'application/json',
  },
  timeout: 15000,
});

export interface ApiErrorInfo {
  status?: number;
  title: string;
  message: string;
  fieldErrors?: Record<string, string[]>;
}

export function extractApiError(error: unknown): ApiErrorInfo {
  if (axios.isAxiosError(error)) {
    if (!error.response) {
      return {
        title: 'Network Error',
        message: 'Unable to reach the backend server. Please verify the API is running and check your connection.',
      };
    }

    const data = error.response.data as {
      title?: string;
      detail?: string;
      errors?: Record<string, string[]>;
    } | undefined;

    return {
      status: error.response.status,
      title: data?.title || `Request Failed (${error.response.status})`,
      message: data?.detail || error.message || 'An unexpected error occurred.',
      fieldErrors: data?.errors,
    };
  }

  if (error instanceof Error) {
    return { title: 'Error', message: error.message };
  }

  return { title: 'Error', message: 'An unexpected error occurred.' };
}
