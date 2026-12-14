// @vitest-environment jsdom
import {
	cleanup,
	render,
	screen,
	fireEvent,
	waitFor,
} from "@testing-library/react";
import { afterEach, test, expect, vi } from "vitest";
import { ChangePassword } from "./ChangePassword";

afterEach(() => {
	cleanup();
	vi.unstubAllGlobals();
});
test.each([204, 401])(
	"validates confirmation and handles status %i",
	async (status) => {
		const send = vi.fn().mockResolvedValue({ status });
		vi.stubGlobal("fetch", send);
		const done = vi.fn();
		render(<ChangePassword done={done} cancel={vi.fn()} />);
		const update = (label: string, value: string) =>
			fireEvent.change(screen.getByLabelText(label), { target: { value } });
		const submit = () =>
			fireEvent.click(screen.getByRole("button", { name: "Save password" }));
		const currentPassword = "Synthetic-old7";
		const newPassword = "Synthetic-new8";
		update("Current password", currentPassword);
		update("New password", newPassword);
		submit();
		await screen.findByText("Passwords do not match");
		expect(send).not.toHaveBeenCalled();
		update("Confirm new password", newPassword);
		submit();
		await waitFor(() => expect(done).toHaveBeenCalledWith(status === 204));
		expect(send).toHaveBeenCalledWith(
			"/api/v1/auth/change-password",
			expect.objectContaining({
				method: "POST",
				body: JSON.stringify({ currentPassword, newPassword }),
			}),
		);
	},
);
