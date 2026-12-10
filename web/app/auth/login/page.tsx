"use client"

import AuthCard, { AuthInput } from "@/components/auth/authCard";
import { useAuthContext } from "@/context/AuthContext"
import { login as loginApi, me as meApi } from "@/lib/auth"
import { useQueryClient } from "@tanstack/react-query";
import { useState } from "react"

export default function Page() {
    const [name, setName] = useState("")
    const [password, setPassword] = useState("")
    const [loading, setLoading] = useState(false)
    const [error, setError] = useState("")
    const { loginContext } = useAuthContext();
    const queryClient = useQueryClient();

    const handleSubmit = async () => {
        setLoading(true);
        setError("");
        try {
            const res = await loginApi(name, password);
            if (!res.success) {
                setError(res.message || "Wrong login or password");
                return;
            }
            const token = res.data.accessToken;
            const meRes = await meApi(token);
            queryClient.clear();
            loginContext(token, meRes.data, "/drive");
        } catch {
            setError("Cannot connect to the server. Try again.");
        } finally {
            setLoading(false);
        }
    }

    return (
        <AuthCard
            title="Log in"
            submitLabel="Log in"
            loading={loading}
            error={error}
            onSubmit={handleSubmit}
            footerText="No account?"
            footerLink={{ href: "/auth/register", label: "Sign up" }}
        >
            <AuthInput placeholder="Username or email" autoComplete="username" type="text" value={name} onChange={(e) => setName(e.target.value)} />
            <AuthInput placeholder="Password" autoComplete="current-password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} />
        </AuthCard>
    )
}
