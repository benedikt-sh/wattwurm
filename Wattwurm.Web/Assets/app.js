document.addEventListener("click", (event) => {
	const button = event.target.closest("button");

	if (button?.dataset.copy) {
		copy(button);
	} else if (button?.matches("[data-toggle-password]")) {
		togglePassword(button);
	} else if (button?.matches("[data-close-dialog]")) {
		button.closest("dialog").close();
	}
});

document.addEventListener("input", (event) => {
	const preview = event.target.form?.querySelector("[data-icon-preview]");

	if (preview && event.target.name === "icon") {
		preview.querySelector("svg").replaceWith(event.target.nextElementSibling.cloneNode(true));
	} else if (preview && event.target.name === "number") {
		preview.querySelector("small").textContent = event.target.value;
	}
});

// Dialogs come from the server as closed element.
document.addEventListener("htmx:after:swap", () => {
	document.querySelector("#dialog > dialog:not([open])")?.showModal();
});

// Closing stops a running request. Without the element, a late answer cannot open the dialog again. The event does not
// bubble, so it has to be captured.
document.addEventListener("close", (event) => {
	if (event.target.matches("#dialog > dialog")) {
		event.target.querySelector("form").dispatchEvent(new Event("htmx:abort"));
		event.target.remove();
	}
}, true);

async function copy(button) {
	try {
		await navigator.clipboard.writeText(button.dataset.copy);
	} catch {
		// The clipboard API only exists with HTTPS or on localhost.
		const input = document.createElement("textarea");
		input.value = button.dataset.copy;
		document.body.append(input);
		input.select();
		document.execCommand("copy");
		input.remove();
		button.focus();
	}

	button.classList.add("copied");
	setTimeout(() => button.classList.remove("copied"), 1600);
}

function togglePassword(button) {
	const input = button.form.elements.password;
	const isHidden = input.type === "password";
	input.type = isHidden ? "text" : "password";
	button.title = button.ariaLabel = isHidden ? "Hide password" : "Show password";
}
