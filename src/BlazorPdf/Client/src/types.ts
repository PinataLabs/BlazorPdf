export interface DotNetCallbacks {
  invokeMethodAsync(method: string, ...args: unknown[]): Promise<unknown>;
}

export interface ViewerOptions {
  page: number;
  zoom: string;
  rotation: number;
  scrollMode: number;
  spreadMode: number;
}

export type LoadSource = { url: string } | { data: Uint8Array };

export const ErrorKind = {
  LoadFailed: 0,
  PasswordRequired: 1,
  InvalidPassword: 2,
  Unknown: 3,
} as const;
export type ErrorKind = (typeof ErrorKind)[keyof typeof ErrorKind];

export interface DocumentInfo {
  pageCount: number;
  title?: string;
  author?: string;
  subject?: string;
  keywords?: string;
  creator?: string;
  producer?: string;
  creationDate?: string;
  modificationDate?: string;
  pdfVersion?: string;
  fileSizeBytes?: number;
}
