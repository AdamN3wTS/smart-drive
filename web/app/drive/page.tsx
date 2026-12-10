"use client"

import FilesGrid from "@/components/files/filesGrid";
import FilesGridLoading from "@/components/files/filesGridLoading";
import { useAuthContext } from "@/context/AuthContext"
import { files as getFiles } from "@/lib/files"
import { FileDto } from "@/models/files";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { BiSearch } from "react-icons/bi";
import { BiUpload } from "react-icons/bi";
import { searchFiles, uploadDone, uploadMedia, uploadURL } from "@/lib/files";
import { use, useRef, useState } from "react";
const TYPES_BY_EXTENSION: Record<string, string> = {
    jpg: "image/jpeg",
    jpeg: "image/jpeg",
    png: "image/png",
    webp: "image/webp",
    pdf: "application/pdf",
    txt: "text/plain",
    md: "text/markdown",
    csv: "text/csv",
    json: "application/json",
    docx: "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
    xlsx: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    pptx: "application/vnd.openxmlformats-officedocument.presentationml.presentation",
    odt: "application/vnd.oasis.opendocument.text",
};
const ACCEPT = Object.keys(TYPES_BY_EXTENSION).map(ext => `.${ext}`).join(",");
const getType = (file: File) => TYPES_BY_EXTENSION[file.name.split(".").pop()!.toLowerCase()];

export default function Page() {
    
    const { isLoggedIn, getValidToken, user, loading } = useAuthContext();
    const [files, setFiles] = useState<File[]>([]);
    const inputRef = useRef<HTMLInputElement>(null);
    const queryClient = useQueryClient();
    const [prompt, setPrompt] = useState("");
    const [results, setResults] = useState<{ source: string, score: number }[] | null>(null);
    const [searching, setSearching] = useState(false);
    const [searchError, setSearchError] = useState(false);
    const [uploading, setUploading] = useState<{ name: string, current: number, total: number } | null>(null);

    const handleSearch = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!prompt.trim() || searching) return;

        setSearching(true);
        setSearchError(false);
        try {
            const token = await getValidToken();
            if (!token) throw new Error("Brak Sesji");
            setResults(await searchFiles(token, prompt.trim()));
        } catch {
            setSearchError(true);
        } finally {
            setSearching(false);
        }
    };
    const handleClick = () => {
        if (uploading) return;
        inputRef.current?.click(); 
    };

    const handleChange = async (e: React.ChangeEvent<HTMLInputElement>) => {
        const fileList = e.target.files;
        if (!fileList) return;

        const selected = Array.from(fileList);
        const arr = selected.filter(f => getType(f));
        if (arr.length < selected.length) {
            alert("Można dodawać tylko zdjęcia (JPG, PNG, WEBP), PDF, dokumenty (DOCX, XLSX, PPTX, ODT) i pliki tekstowe (TXT, MD, CSV, JSON)");
        }
        setFiles(arr);
        e.target.value = "";

        try {
        const token = await getValidToken(); 

        for (const [index, file] of arr.entries()) {
            setUploading({ name: file.name, current: index + 1, total: arr.length });
            const type = getType(file);
            const res = await uploadMedia(token!, file.name, file.size, type);
            console.log(res);
            if (!res.success) {
                alert(res.message);
                continue;
            }
            const fileId = res.data.fileId;
            const url = res.data.url;
            console.log(fileId)
            console.log(url)

            const res2 = await uploadURL(file,url,type,file.size);
            console.log(res2);
            const token2 = await getValidToken();             
            if(res2.ok){
                const res3 = await uploadDone(fileId,token2!);
                if(res3!.ok){
                    const body = await res3!.json();

                    const newFile: FileDto = {
                        id: body.data.id,
                        contentType: body.data.contentType,
                        name: body.data.fileName,
                        url: body.data.fileUrl
                    };

                    queryClient.setQueryData(["files"], (old: any) =>
                        old && { ...old, data: [...old.data, newFile] }
                    );
                }
            } else {
                alert(`Nie udało się dodać pliku ${file.name}`);
            }
        }
        } catch {
            alert("Błąd podczas dodawania plików");
        } finally {
            setUploading(null);
        }
    };
    const { data, isLoading, isError } = useQuery({
        queryKey: ["files"],
        enabled: !loading && isLoggedIn,
        queryFn: async () => {
            const token = await getValidToken();
            if (!token) throw new Error("Brak Sesji");
            return getFiles(token);
        }
    });
    
    const showSkeleton = loading || isLoading || searching;

    const allFiles = (data?.data ?? []) as FileDto[];
    const uploadsLeft = user?.fileLimit != null ? Math.max(0, user.fileLimit - allFiles.length) : null;
    const scores: Record<string, number> = {};
    for (const r of results ?? []) {
        scores[r.source] = Math.max(r.score, scores[r.source] ?? r.score);
    }
    const visibleFiles = results
        ? [...new Set(results.map(r => r.source))].flatMap(id => allFiles.filter(f => f.id === id))
        : allFiles;

    if (!loading && !isLoggedIn) {
        return (
            <div className="flex-1 flex flex-col items-center justify-center gap-4 text-white">
                <p>Musisz się zalogować, żeby zobaczyć dysk.</p>
                <a href="/auth/login" className="rounded-full bg-sky-500 hover:bg-sky-400 px-6 py-3">Zaloguj się</a>
            </div>
        );
    }

    

   return (
        <div className="relative h-screen w-full  flex flex-col items-center gap-4 pt-10 ">
            <div onClick={handleClick} className={`group absolute top-4 right-4 w-12 h-12 rounded-full flex items-center justify-center transition-all z-10 ${uploading ? "bg-sky-500 cursor-wait" : "bg-sky-500/40 hover:bg-sky-500 hover:w-24 cursor-pointer"}`}>
                {uploading ? (
                    <span className="w-6 h-6 rounded-full border-2 border-white border-t-transparent animate-spin" />
                ) : (
                    <>
                        <BiUpload className="text-white/40 text-3xl group-hover:hidden" />
                        <span className="hidden text-white text-xl group-hover:block"><BiUpload className="text-white text-3xl " /></span>
                    </>
                )}
                 <input
                    ref={inputRef}
                    type="file"
                    accept={ACCEPT}
                    onChange={handleChange}
                    style={{ display: "none" }}
                    multiple
                />
            </div>

            {user?.isTrial && data && (
                <div className="shrink-0 mx-20 rounded-2xl bg-sky-500/20 text-sky-300 text-sm text-center px-4 py-2">
                    Trial account: you can add <b>{uploadsLeft}</b> more files (max 5 MB each).
                    Try searching for &quot;red planet&quot;. AI may need a minute to read the sample files.
                </div>
            )}

            {uploading && (
                <div role="status" className="fixed bottom-28 right-4 z-20 flex items-center gap-3 max-w-xs rounded-2xl bg-neutral-700 text-white shadow-lg px-4 py-3">
                    <span className="shrink-0 w-5 h-5 rounded-full border-2 border-sky-500 border-t-transparent animate-spin" />
                    <div className="min-w-0">
                        <p className="text-sm">Dodawanie pliku {uploading.current} z {uploading.total}...</p>
                        <p className="text-xs text-neutral-400 truncate">{uploading.name}</p>
                    </div>
                </div>
            )}

            {showSkeleton  && (
                <div className="flex-1 min-h-0 w-[calc(80%+0.5rem)] flex flex-col text-white py-4">
                    <FilesGridLoading />
                </div>
            )}
            {isError && <p>Błąd pobierania plików</p>}

            {searchError && <p className="text-white">Błąd wyszukiwania</p>}
            {results && !searching && visibleFiles.length === 0 && <p className="text-white">Nic nie znaleziono</p>}

            {data && !searching && (
                <div className="flex-1 min-h-0 w-[calc(80%+0.5rem)] flex flex-col text-white py-4">
                    <FilesGrid files={visibleFiles} scores={results ? scores : undefined} />
                </div>
            )}

            <form onSubmit={handleSearch} className="shrink-0 bg-neutral-600 h-14 lg:h-12 w-4/5 lg:w-3/5 rounded-full py-0.5 my-8 flex">
                <input
                    className="flex-1 min-w-0 text-white outline-none h-full rounded-full p-4 ml-3"
                    placeholder="type prompt..."
                    type="text"
                    value={prompt}
                    onChange={(e) => {
                        setPrompt(e.target.value);
                        if (!e.target.value) {
                            setResults(null);
                            setSearchError(false);
                        }
                    }}
                />
                <div className="h-full flex justify-end items-center px-4">
                    <button type="submit" disabled={searching} aria-label="Szukaj" className="w-14 h-10 lg:w-12 lg:h-8 rounded-full flex justify-center items-center bg-sky-500 cursor-pointer disabled:opacity-50">
                        <BiSearch className="text-white text-3xl" />
                    </button>
                </div>
            </form>
        </div>
    );
}