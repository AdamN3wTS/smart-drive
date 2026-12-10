export default function FilesGridLoading() {
    return (
        <div className="flex-1 min-h-0 w-full overflow-y-auto p-1">
            <div className="grid grid-cols-2 md:grid-cols-4 xl:grid-cols-5 gap-4">
                {Array.from({ length: 10 }).map((_, i) => (
                    <div key={i} className="aspect-square">
                        <div className="w-full h-full rounded-2xl bg-neutral-800 animate-pulse" />
                    </div>
                ))}
            </div>
        </div>
    );
}