import type {
  EmploymentData,
  EmploymentRequest,
  StateCode,
} from '../types/employment';

const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000/api/employment';

async function handleResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    let message = `${response.status} ${response.statusText}`;
    try {
      const body = await response.json();
      if (body?.error) {
        message = body.error;
      }
    } catch {
      // ignore JSON parse errors
    }
    throw new Error(message);
  }
  return (await response.json()) as T;
}

export async function fetchStates(): Promise<StateCode[]> {
  const response = await fetch(`${API_BASE_URL}/states`);
  return handleResponse<StateCode[]>(response);
}

export async function fetchQuarters(): Promise<string[]> {
  const response = await fetch(`${API_BASE_URL}/quarters`);
  return handleResponse<string[]>(response);
}

export async function searchEmployment(
  request: EmploymentRequest,
): Promise<EmploymentData[]> {
  const response = await fetch(`${API_BASE_URL}/search`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(request),
  });
  return handleResponse<EmploymentData[]>(response);
}

export async function getDefaultQuarter(): Promise<string> {
  const response = await fetch(`${API_BASE_URL}/default-quarter`);
  return handleResponse<string>(response);
}