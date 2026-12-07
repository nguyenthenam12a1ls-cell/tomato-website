import axiosClient from "./axiosClient";

export const voucherApi = {
    list: () => axiosClient.get("/api/voucher/list"),
    apply: (code, orderAmount) =>
        axiosClient.post("/api/voucher/apply", { code, orderAmount }),
};
