document.addEventListener("DOMContentLoaded", function () {

    const form = document.getElementById("payment-form");
    const button = document.getElementById("pay-button");
    const message = document.getElementById("payment-message");

    if (!form || !button || !message) {
        return;
    }

    const token = form.querySelector(
        'input[name="__RequestVerificationToken"]'
    )?.value;

    const orderUrl = form.getAttribute("action");
    const verifyUrl = form.dataset.verifyUrl;
    const bookingUrl = form.dataset.bookingUrl;

    if (!token || !orderUrl || !verifyUrl || !bookingUrl) {
        button.disabled = true;
        message.textContent = "Payment configuration unavailable.";
        return;
    }

    button.addEventListener("click", async function () {

        button.disabled = true;
        message.textContent = "Creating payment order...";

        let verificationStarted = false;

        try {

            const orderResponse = await fetch(orderUrl, {
                method: "POST",
                headers: {
                    "RequestVerificationToken": token,
                    "Accept": "application/json"
                }
            });

            if (!orderResponse.ok) {
                throw new Error("Order creation failed.");
            }

            const order = await orderResponse.json();

            if (!order.keyId?.startsWith("rzp_test_") ||
                !order.orderId ||
                !Number.isSafeInteger(order.amountPaise) ||
                order.amountPaise <= 0 ||
                order.currency !== "INR") {

                throw new Error("Invalid test-mode order.");
            }

            const options = {

                key: order.keyId,
                amount: order.amountPaise,
                currency: order.currency,
                order_id: order.orderId,

                name: "FarmShare",
                description: "Equipment Rental Payment",

                handler: async function (response) {

                    verificationStarted = true;

                    message.textContent = "Verifying payment...";

                    try {

                        const verifyResponse = await fetch(verifyUrl, {
                            method: "POST",
                            headers: {
                                "Content-Type": "application/json",
                                "RequestVerificationToken": token
                            },
                            body: JSON.stringify({
                                razorpayOrderId: response.razorpay_order_id,
                                razorpayPaymentId: response.razorpay_payment_id,
                                razorpaySignature: response.razorpay_signature
                            })
                        });

                        const result = await verifyResponse.json();

                        if (verifyResponse.ok && result.success) {

                            message.textContent = result.message;

                            window.location.href = bookingUrl;

                        } else {

                            message.textContent =
                                "Verification unsuccessful. Check payment status before paying again.";
                        }

                    } catch (error) {

                        message.textContent =
                            "Unable to verify payment. Check payment status before paying again.";
                    }
                },

                modal: {
                    ondismiss: function () {

                        if (!verificationStarted) {
                            button.disabled = false;
                            message.textContent = "Checkout closed.";
                        }
                    }
                },

                theme: {
                    color: "#287346"
                }
            };

            const razorpay = new Razorpay(options);

            razorpay.on("payment.failed", function () {

                message.textContent = "Payment attempt failed.";
            });

            razorpay.open();

        } catch (error) {

            message.textContent =
                "Unable to start checkout. Check order status before retrying.";
        }
    });
});