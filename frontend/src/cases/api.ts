import { csrfToken } from '../auth/api'
import type { DocumentItem } from '../documents/api'

export type CourtCaseStatus = { id: number; name: string }
export type CourtCase = { id: string; title: string; createdAt: string; status: CourtCaseStatus }

const casesPath = '/api/cases'
const statusesPath = '/api/case-statuses'
const caseErrors: Record<number, string> = {
  404: 'Дело или документ недоступны.',
  409: 'Документ уже привязан к другому делу.',
}

async function request(path: string, method = 'GET', body?: object, errors = caseErrors) {
  const headers = new Headers()
  if (method !== 'GET') headers.set('X-XSRF-TOKEN', await csrfToken())
  if (body) headers.set('Content-Type', 'application/json')
  const response = await fetch(path, {
    method, headers, credentials: 'same-origin', cache: 'no-store',
    body: body ? JSON.stringify(body) : undefined,
  })
  if (response.status === 401) throw new Error('Сессия завершилась. Войдите снова.')
  if (!response.ok) throw new Error(errors[response.status] ?? 'Не удалось выполнить запрос к судебным делам.')
  return response
}

export async function listCases(): Promise<CourtCase[]> {
  return (await request(casesPath)).json()
}

export async function createCase(title: string): Promise<CourtCase> {
  return (await request(casesPath, 'POST', { title })).json()
}

export async function listCaseDocuments(id: string): Promise<DocumentItem[]> {
  return (await request(`${casesPath}/${id}/documents`)).json()
}

export async function changeCaseDocument(id: string, documentId: string, attach: boolean) {
  await request(`${casesPath}/${id}/documents/${documentId}`, attach ? 'PUT' : 'DELETE')
}

export async function listCaseStatuses(): Promise<CourtCaseStatus[]> {
  return (await request(statusesPath, 'GET', undefined, {})).json()
}

export async function createCaseStatus(name: string): Promise<CourtCaseStatus> {
  return (await request(statusesPath, 'POST', { name }, {
    400: 'Введите название статуса длиной от 1 до 50 символов.',
    409: 'Статус с таким названием уже существует.',
  })).json()
}

export async function setCaseStatus(caseId: string, statusId: number): Promise<void> {
  await request(`${casesPath}/${caseId}/status`, 'PUT', { statusId }, {
    404: 'Дело или выбранный статус недоступны.',
  })
}
