// Hiển thị ảnh được chọn từ input file lên thẻ img
// (Thẻ input có thuộc tính data-img-preview trỏ đến id của thẻ img dung để hiển thị ảnh)
function previewImage(input) {
    if (!input.files || !input.files[0]) return;

    const previewId = input.dataset.imgPreview; // lấy data-img-preview
    if (!previewId) return;

    const img = document.getElementById(previewId);
    if (!img) return;

    const reader = new FileReader();
    reader.onload = function (e) {
        img.src = e.target.result;
    };
    reader.readAsDataURL(input.files[0]);
}

// Tìm kiếm phân trang bằng AJAX
function paginationSearch(event, form, page) {
    if (event) event.preventDefault();
    if (!form) return;

    const url = form.action;
    const method = (form.method || "GET").toUpperCase();
    const targetId = form.dataset.target;

    const formData = new FormData(form);
    formData.append("page", page);

    let fetchUrl = url;
    if (method === "GET") {
        const params = new URLSearchParams(formData).toString();
        fetchUrl = url + "?" + params;
    }

    let targetEl = null;
    if (targetId) {
        targetEl = document.getElementById(targetId);
        if (targetEl) {
            targetEl.innerHTML = `
                <div class="text-center py-4">
                    <span>Đang tải dữ liệu...</span>
                </div>`;
        }
    }

    fetch(fetchUrl, {
        method: method,
        body: method === "GET" ? null : formData
    })
    .then(res => res.text())
    .then(html => {
        if (targetEl) {
            targetEl.innerHTML = html;
        }
    })
    .catch(() => {
        if (targetEl) {
            targetEl.innerHTML = `
                <div class="text-danger">
                    Không tải được dữ liệu
                </div>`;
        }
    });
}

// Mở modal và load nội dung từ link vào modal
(function () {
    //dialogModal là id của modal dùng chung đuơc định nghĩa trong _Layout.cshtml
    const modalEl = document.getElementById("dialogModal");
    if (!modalEl) return;

    const modalContent = modalEl.querySelector(".modal-content");

    // Clear nội dung khi modal đóng
    modalEl.addEventListener('hidden.bs.modal', function () {
        modalContent.innerHTML = '';
    });

    window.openModal = function (event, link) {
        if (!link) return;
        if (event) event.preventDefault();

        const url = link.getAttribute("href");

        // Hiển thị loading
        modalContent.innerHTML = `
            <div class="modal-body text-center py-5">
                <span>Đang tải dữ liệu...</span>
            </div>`;

        // Khởi tạo modal (chỉ tạo 1 lần)
        let modal = bootstrap.Modal.getInstance(modalEl);
        if (!modal) {
            modal = new bootstrap.Modal(modalEl, {
                backdrop: 'static',
                keyboard: false
            });
        }

        modal.show();

        // Load nội dung
        fetch(url)
            .then(res => res.text())
            .then(html => {
                modalContent.innerHTML = html;
            })
            .catch(() => {
                modalContent.innerHTML = `
                    <div class="modal-body text-danger">
                        Không tải được dữ liệu
                    </div>`;
            });
    };

    window.OpenModal = window.openModal;

    window.deleteOrder = async function (orderId) {
        if (!orderId || orderId <= 0) {
            alert('Mã đơn hàng không hợp lệ.');
            return;
        }

        try {
            const response = await fetch(`/Order/DeleteConfirmed/${orderId}`, {
                method: 'POST'
            });
            if (!response.ok) throw new Error('Lỗi kết nối hệ thống.');
            const result = await response.json();
            if (result.code === 0) {
                alert('Lỗi: ' + result.message);
            } else {
                const modalEl = document.getElementById('dialogModal');
                const modal = bootstrap.Modal.getInstance(modalEl);
                if (modal) modal.hide();
                window.location.href = '/Order/Index';
            }
        } catch (error) {
            console.error(error);
            alert('Không thể xóa đơn hàng. Vui lòng thử lại.');
        }
    };

        window.acceptOrder = async function (orderId) {
            if (!orderId || orderId <= 0) {
                alert('Mã đơn hàng không hợp lệ.');
                return;
            }

            try {
                console.log('Duyệt đơn hàng ' + orderId);
                const response = await fetch(`/Order/AcceptConfirmed/${orderId}`, {
                    method: 'POST'
                });
                console.log('Response status:', response.status);
                if (!response.ok) throw new Error('Lỗi kết nối hệ thống.');
                const result = await response.json();
                console.log('Response data:', result);
                if (result.code === 0) {
                    alert('Lỗi: ' + result.message);
                } else {
                    const modalEl = document.getElementById('dialogModal');
                    const modal = bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl);
                    modal.hide();
                    alert('Đơn hàng đã được duyệt thành công!');
                    setTimeout(() => {
                        window.location.href = '/Order';
                    }, 500);
                }
            } catch (error) {
                console.error('Lỗi khi duyệt đơn hàng:', error);
                alert('Không thể duyệt đơn hàng. Vui lòng thử lại.');
            }
        };
