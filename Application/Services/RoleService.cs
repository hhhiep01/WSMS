using Application.Interface;
using Application.Common;
using Application.Request.Role;
using Application.Response;
using Application.Response.Role;
using AutoMapper;
using Domain.Entity;

namespace Application.Services
{
    public class RoleService : IRoleService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public RoleService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<ApiResponse> GetAllAsync(RoleQueryRequest request)
        {
            var response = new ApiResponse();
            var (roles, totalCount) = await _unitOfWork.Roles.GetPagedAsync(request);
            var items = _mapper.Map<IEnumerable<RoleResponse>>(roles);

            return response.SetOk(new PagedResult<RoleResponse>(
                items, totalCount, request.PageNumber, request.PageSize));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var role = await _unitOfWork.Roles.GetAsync(x => x.Id == id);

            return role == null
                ? response.SetNotFound(message: "Role not found")
                : response.SetOk(_mapper.Map<RoleResponse>(role));
        }

        public async Task<ApiResponse> CreateAsync(CreateRoleRequest request)
        {
            var response = new ApiResponse();
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return response.SetBadRequest(message: "Role name is required");
            }

            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return response.SetBadRequest(message: "Role code is required");
            }

            var roleCode = request.Code.Trim();
            var roleName = request.Name.Trim();
            var existingRole = await _unitOfWork.Roles.GetAsync(x => x.Name == roleName || x.Code == roleCode);
            if (existingRole != null)
            {
                return response.SetBadRequest(message: existingRole.Code == roleCode
                    ? "Role code already exists"
                    : "Role name already exists");
            }

            var role = _mapper.Map<Role>(request);
            await _unitOfWork.Roles.AddAsync(role);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create role successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateRoleRequest request)
        {
            var response = new ApiResponse();
            var role = await _unitOfWork.Roles.GetAsync(x => x.Id == id);
            if (role == null)
            {
                return response.SetNotFound(message: "Role not found");
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return response.SetBadRequest(message: "Role name is required");
            }

            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return response.SetBadRequest(message: "Role code is required");
            }

            var roleCode = request.Code.Trim();
            var roleName = request.Name.Trim();
            var existingRole = await _unitOfWork.Roles.GetAsync(x => (x.Name == roleName || x.Code == roleCode) && x.Id != id);
            if (existingRole != null)
            {
                return response.SetBadRequest(message: existingRole.Code == roleCode
                    ? "Role code already exists"
                    : "Role name already exists");
            }

            _mapper.Map(request, role);
            role.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update role successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var role = await _unitOfWork.Roles.GetAsync(x => x.Id == id);
            if (role == null)
            {
                return response.SetNotFound(message: "Role not found");
            }

            await _unitOfWork.Roles.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete role successfully");
        }
    }
}
