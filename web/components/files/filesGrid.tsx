import { FileDto } from "@/models/files";
import { BiFile } from "react-icons/bi";

export default function FilesGrid({files, scores} : {files:FileDto[], scores?:Record<string, number>}) {
    return (
        <div className="flex-1 min-h-0 w-full overflow-y-auto p-1">
            <div className="grid grid-cols-2 md:grid-cols-4 xl:grid-cols-5 gap-4">
                {files.map((file) => (
                    <div key={file.id} className="aspect-square">
                        <a
                            href={file.url}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="group w-full h-full flex flex-col rounded-2xl overflow-hidden bg-neutral-800 hover:bg-neutral-700 hover:ring-2 hover:ring-sky-500 transition-all"
                        >
                            <div className="flex-1 min-h-0 flex items-center justify-center overflow-hidden">
                                {file.contentType.startsWith("image/") ? (
                                    <img src={file.url} alt={file.name} className="w-full h-full object-cover group-hover:scale-105 transition-transform" />
                                ) : (
                                    <BiFile className="text-5xl text-sky-500" />
                                )}
                            </div>
                            <p className="shrink-0 truncate px-3 py-2 text-sm text-neutral-200" title={file.name}>
                                {file.name}
                            </p>
                            {scores && (
                                <p className="shrink-0 px-3 pb-2 -mt-1 text-xs text-sky-400">
                                    score: {scores[file.id]?.toFixed(3)}
                                </p>
                            )}
                        </a>
                    </div>
                ))}
            </div>
        </div>
    );
}