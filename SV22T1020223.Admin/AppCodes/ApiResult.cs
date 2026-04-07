namespace SV22T1020223.Admin.AppCodes
{
    /// <summary>
    /// Bieu dien ket qua tra ve cua API (dang JSON)
    /// </summary>
    public class ApiResult

        
    { 
        /// <summary>
        /// Ctor
        /// </summary>
        /// <param name="code"></param>
        /// <param name="message"></param>
        public ApiResult(int code, string message = "") 
        {
            Code = code;
            Message = message;
        }
        /// <summary>
    /// Ma thong bao ket qua(Neu la 0 thi tuc la loi hoac khong thanh conh)
    /// </summary>
        public int Code { get; set; }
        /// <summary>
        /// Thong bao loi neu co
        /// </summary>
        public string Message { get; set; }
    }
}
