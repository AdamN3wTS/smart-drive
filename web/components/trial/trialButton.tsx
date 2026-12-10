"use client"

import { useAuthContext } from "@/context/AuthContext";
import { me, startTrial } from "@/lib/auth";
import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";

export default function TrialButton() {
    const { loading, isLoggedIn, loginContext, logout } = useAuthContext();
    const queryClient = useQueryClient();
    const [starting, setStarting] = useState(false);
    const [error, setError] = useState("");
    const busy = useRef(false);

    const start = async () => {
        if (busy.current) return;
        busy.current = true;
        setStarting(true);
        setError("");
        try {
            if (isLoggedIn) {
                await logout();
            }
            queryClient.clear();
            const res = await startTrial();
            if (!res.success) throw new Error(res.message);
            const token = res.data.accessToken;
            const meRes = await me(token);
            if (!meRes.success) throw new Error(meRes.message);
            loginContext(token, meRes.data, "/drive");
        } catch (e) {
            setError(e instanceof Error && e.message ? e.message : "Something went wrong, try again.");
            setStarting(false);
            busy.current = false;
        }
    };

    useEffect(() => {
        if (!loading && new URLSearchParams(window.location.search).get("testuser") === "true") {
            start();
        }
    }, [loading]);

    return (
        <div className="flex flex-col items-center gap-2">
            <button
                onClick={start}
                disabled={starting || loading}
                className="flex items-center gap-3 rounded-full bg-sky-500 hover:bg-sky-400 px-8 py-4 text-lg font-semibold transition-colors cursor-pointer disabled:opacity-60 disabled:cursor-wait"
            >
                {starting && <span className="w-5 h-5 rounded-full border-2 border-white border-t-transparent animate-spin" />}
                {starting ? "Setting up your test drive..." : "Try it as a test user"}
            </button>
            {error && <p className="text-sm text-red-400">{error}</p>}
        </div>
    );
}
