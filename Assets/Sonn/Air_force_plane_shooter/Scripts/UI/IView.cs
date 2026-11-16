using System.Threading;

namespace Sonn.Air_Force_Plane_Shooter
{
    public interface IView
    {
        /// <summary>
        /// Khởi tạo UI và truyền CancellationToken từ UI Manager.
        /// </summary>
        void Initialize(CancellationToken propagateCancellationToken);

        /// <summary>
        /// Tạo CancellationTokenSource liên kết với vòng đời của View và UI Manager.
        /// </summary>
        CancellationTokenSource CreateLinkedTokenSource();

        /// <summary>
        /// Truyền CancellationToken từ UI Manager xuống View.
        /// </summary>
        void PropagateCancellationToken(CancellationToken cancellationToken);

        /// <summary>
        /// Hiển thị UI.
        /// </summary>
        void Show();

        /// <summary>
        /// Ẩn UI.
        /// </summary>
        void Hide();
    }
}