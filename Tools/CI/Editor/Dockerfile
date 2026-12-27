ARG UNITY_IMAGE
FROM ${UNITY_IMAGE}
# 기존 GameCI 진입점과 에디터를 그대로 두고 프로젝트 빌드 출력만 복사한다.
COPY --chmod=755 unity-editor /opt/wptt-diagnostics/unity-editor
ENV PATH="/opt/wptt-diagnostics:${PATH}"
