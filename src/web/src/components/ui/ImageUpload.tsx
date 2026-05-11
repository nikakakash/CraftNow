'use client';

import { useState, useRef, useCallback } from 'react';
import { api } from '@/lib/api';
import { cn } from '@/lib/utils';
import { useLanguage } from '@/lib/i18n';
import { Spinner } from './Spinner';
import { Camera } from 'lucide-react';

interface ImageUploadProps {
  onUpload: (url: string) => void;
  multiple?: boolean;
  onMultiUpload?: (urls: string[]) => void;
  type?: 'profiles' | 'jobs' | 'portfolio' | 'verifications';
  currentImage?: string;
  maxFiles?: number;
}

interface UploadingFile {
  id: string;
  file: File;
  preview: string;
  status: 'uploading' | 'done' | 'error';
  url?: string;
}

export function ImageUpload({
  onUpload,
  multiple = false,
  onMultiUpload,
  type = 'jobs',
  currentImage,
  maxFiles = 5,
}: ImageUploadProps) {
  const [files, setFiles] = useState<UploadingFile[]>([]);
  const [dragOver, setDragOver] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const { t } = useLanguage();

  const uploadFile = useCallback(
    async (file: File): Promise<UploadingFile> => {
      const id = Math.random().toString(36).slice(2);
      const preview = URL.createObjectURL(file);
      const entry: UploadingFile = { id, file, preview, status: 'uploading' };

      try {
        const url = await api.files.upload(file, type);
        return { ...entry, status: 'done', url };
      } catch {
        return { ...entry, status: 'error' };
      }
    },
    [type]
  );

  const handleFiles = useCallback(
    async (incoming: FileList | File[]) => {
      const fileArray = Array.from(incoming).filter((f) =>
        f.type.startsWith('image/')
      );
      if (fileArray.length === 0) return;

      if (!multiple) {
        const id = Math.random().toString(36).slice(2);
        const preview = URL.createObjectURL(fileArray[0]);
        const entry: UploadingFile = {
          id,
          file: fileArray[0],
          preview,
          status: 'uploading',
        };
        setFiles([entry]);

        try {
          const url = await api.files.upload(fileArray[0], type);
          setFiles([{ ...entry, status: 'done', url }]);
          onUpload(url);
        } catch {
          setFiles([{ ...entry, status: 'error' }]);
        }
        return;
      }

      const remaining = maxFiles - files.length;
      const toUpload = fileArray.slice(0, remaining);
      if (toUpload.length === 0) return;

      const placeholders: UploadingFile[] = toUpload.map((f) => ({
        id: Math.random().toString(36).slice(2),
        file: f,
        preview: URL.createObjectURL(f),
        status: 'uploading' as const,
      }));

      setFiles((prev) => [...prev, ...placeholders]);

      const results = await Promise.all(
        toUpload.map((f, i) =>
          uploadFile(f).then((result) => ({ ...result, id: placeholders[i].id, preview: placeholders[i].preview }))
        )
      );

      setFiles((prev) => {
        const updated = prev.map((existing) => {
          const result = results.find((r) => r.id === existing.id);
          return result || existing;
        });
        return updated;
      });

      const urls = results
        .filter((r) => r.status === 'done' && r.url)
        .map((r) => r.url!);
      if (urls.length > 0 && onMultiUpload) {
        const allUrls = [
          ...files.filter((f) => f.status === 'done' && f.url).map((f) => f.url!),
          ...urls,
        ];
        onMultiUpload(allUrls);
        // Clear internal files — the parent now owns the URLs
        // and renders them in its own grid (e.g. PortfolioSection)
        setFiles([]);
      }
    },
    [multiple, files, maxFiles, type, onUpload, onMultiUpload, uploadFile]
  );

  const handleDrop = useCallback(
    (e: React.DragEvent) => {
      e.preventDefault();
      setDragOver(false);
      handleFiles(e.dataTransfer.files);
    },
    [handleFiles]
  );

  const handleRemove = useCallback(
    (id: string) => {
      setFiles((prev) => prev.filter((f) => f.id !== id));
      // Call onMultiUpload outside the state updater to avoid
      // "Cannot update a component while rendering a different component"
      if (multiple && onMultiUpload) {
        const updated = files.filter((f) => f.id !== id);
        const urls = updated
          .filter((f) => f.status === 'done' && f.url)
          .map((f) => f.url!);
        onMultiUpload(urls);
      }
    },
    [multiple, onMultiUpload, files]
  );

  const hasImage = files.length > 0 || currentImage;
  const isSingleWithPreview = !multiple && (files.length > 0 || currentImage);

  return (
    <div className="w-full">
      <div
        onDragOver={(e) => {
          e.preventDefault();
          setDragOver(true);
        }}
        onDragLeave={() => setDragOver(false)}
        onDrop={handleDrop}
        onClick={() => inputRef.current?.click()}
        className={cn(
          'relative cursor-pointer transition-all duration-200 rounded-xl',
          'border-2 border-dashed',
          dragOver
            ? 'border-amber-500 bg-amber-50'
            : 'border-stone-300 bg-white hover:border-amber-500/50',
          !multiple && isSingleWithPreview
            ? 'w-32 h-32 rounded-full mx-auto overflow-hidden'
            : 'p-6'
        )}
      >
        {!multiple && isSingleWithPreview ? (
          <div className="w-full h-full relative">
            {files.length > 0 && files[0].status === 'uploading' ? (
              <div className="w-full h-full flex items-center justify-center bg-stone-100">
                <Spinner size="sm" />
              </div>
            ) : (
              // eslint-disable-next-line @next/next/no-img-element
              <img
                src={
                  files.length > 0 && files[0].url
                    ? files[0].url
                    : currentImage
                }
                alt="Profile"
                className="w-full h-full object-cover"
              />
            )}
            <div className="absolute inset-0 bg-black/40 opacity-0 hover:opacity-100 transition-opacity flex items-center justify-center">
              <span className="text-white text-xs font-medium">
                {t('imageUpload.change')}
              </span>
            </div>
          </div>
        ) : !multiple && !isSingleWithPreview ? (
          <div className="text-center py-4">
            <Camera className="w-8 h-8 text-stone-400 mx-auto mb-2" />
            <p className="text-stone-500 text-sm">
              {t('imageUpload.chooseOrDrop')}
            </p>
          </div>
        ) : (
          !hasImage || files.length < maxFiles ? (
            <div className="text-center py-2">
              <Camera className="w-8 h-8 text-stone-400 mx-auto mb-2" />
              <p className="text-stone-500 text-sm">
                {t('imageUpload.chooseOrDrop')}
              </p>
              <p className="text-stone-400 text-xs mt-1">
                {t('imageUpload.maxFiles').replace('{n}', String(maxFiles))}
              </p>
            </div>
          ) : null
        )}
      </div>

      <input
        ref={inputRef}
        type="file"
        accept="image/*"
        multiple={multiple}
        className="hidden"
        onChange={(e) => {
          if (e.target.files) handleFiles(e.target.files);
          e.target.value = '';
        }}
      />

      {multiple && files.length > 0 && (
        <div className="grid grid-cols-3 sm:grid-cols-5 gap-3 mt-4">
          {files.map((f) => (
            <div
              key={f.id}
              className="relative aspect-square rounded-xl overflow-hidden border border-[#e8e2d6] bg-stone-100"
            >
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img
                src={f.preview}
                alt=""
                className="w-full h-full object-cover"
              />
              {f.status === 'uploading' && (
                <div className="absolute inset-0 bg-black/50 flex items-center justify-center">
                  <Spinner size="sm" />
                  <span className="text-white text-xs ml-1">
                    {t('imageUpload.uploading')}
                  </span>
                </div>
              )}
              {f.status === 'error' && (
                <div className="absolute inset-0 bg-red-500/30 flex items-center justify-center">
                  <span className="text-red-600 text-xs">{t('imageUpload.errorText')}</span>
                </div>
              )}
              {f.status === 'done' && (
                <button
                  type="button"
                  onClick={(e) => {
                    e.stopPropagation();
                    handleRemove(f.id);
                  }}
                  className="absolute top-1 right-1 w-6 h-6 rounded-full bg-black/60 text-white flex items-center justify-center text-xs hover:bg-red-500 transition-colors"
                >
                  x
                </button>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
