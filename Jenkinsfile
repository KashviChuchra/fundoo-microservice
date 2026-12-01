
pipeline {
    agent any

    environment {
        DOCKER_HUB_USER = 'kashvichuchra'
        K8S_NAMESPACE = 'fundoo'
        KUBECONFIG = '/var/jenkins_home/.kube/config'
    }

    stages {

        stage('Checkout Code') {
            steps {
                echo 'Checking out FundooMicroservice repository'
                checkout scm
            }
        }

        stage('Build and Push Microservices') {
            steps {
                withCredentials([
                    usernamePassword(
                        credentialsId: 'docker-hub-creds',
                        usernameVariable: 'DOCKER_USER',
                        passwordVariable: 'DOCKER_PASS'
                    )
                ]) {
                    sh '''
                        set -e

                        IMAGE_TAG="${BUILD_NUMBER}"

                        echo "$DOCKER_PASS" | docker login \
                            -u "$DOCKER_USER" --password-stdin

                        build_push() {
                            SERVICE=$1
                            PROJECT_PATH=$2

                            IMAGE="${DOCKER_HUB_USER}/fundoo-microservice-${SERVICE}"

                            echo "Building ${SERVICE} service..."

                            docker build \
                                --build-arg PROJECT_PATH="${PROJECT_PATH}" \
                                -t "${IMAGE}:${IMAGE_TAG}" \
                                -t "${IMAGE}:live" .

                            docker push "${IMAGE}:${IMAGE_TAG}"
                            docker push "${IMAGE}:live"
                        }

                        build_push api-gateway \
                            src/ApiGateway/Fundoo.ApiGateway/Fundoo.ApiGateway.csproj

                        build_push user-api \
                            src/Services/User/Fundoo.User.Api/Fundoo.User.Api.csproj

                        build_push notes-api \
                            src/Services/Notes/Fundoo.Notes.Api/Fundoo.Notes.Api.csproj

                        build_push messaging-api \
                            src/Services/Messaging/Fundoo.Messaging.API/Fundoo.Messaging.API.csproj

                        docker logout
                    '''
                }
            }
        }

        stage('Apply Kubernetes Resources') {
            steps {
                sh '''
                    set -e
                    kubectl --kubeconfig="$KUBECONFIG" apply -k k8s/
                '''
            }
        }
        stage('Deploy to Kubernetes') {
            steps {
                sh '''
                    set -e

                    IMAGE_TAG="${BUILD_NUMBER}"

                    kubectl --kubeconfig="$KUBECONFIG" \
                        set image deployment/api-gateway \
                        api-gateway=${DOCKER_HUB_USER}/fundoo-microservice-api-gateway:${IMAGE_TAG} \
                        -n ${K8S_NAMESPACE}

                    kubectl --kubeconfig="$KUBECONFIG" \
                        set image deployment/user-api \
                        user-api=${DOCKER_HUB_USER}/fundoo-microservice-user-api:${IMAGE_TAG} \
                        -n ${K8S_NAMESPACE}

                    kubectl --kubeconfig="$KUBECONFIG" \
                        set image deployment/notes-api \
                        notes-api=${DOCKER_HUB_USER}/fundoo-microservice-notes-api:${IMAGE_TAG} \
                        -n ${K8S_NAMESPACE}

                    kubectl --kubeconfig="$KUBECONFIG" \
                        set image deployment/messaging-api \
                        messaging-api=${DOCKER_HUB_USER}/fundoo-microservice-messaging-api:${IMAGE_TAG} \
                        -n ${K8S_NAMESPACE}
                '''
            }
        }

        stage('Verify Kubernetes Rollout') {
            steps {
                sh '''
                    set -e

                    kubectl --kubeconfig="$KUBECONFIG" \
                        rollout status statefulset/fundoo-postgres \
                        -n ${K8S_NAMESPACE} --timeout=300s

                    kubectl --kubeconfig="$KUBECONFIG" \
                        rollout status deployment/fundoo-kafka \
                        -n ${K8S_NAMESPACE} --timeout=300s

                    kubectl --kubeconfig="$KUBECONFIG" \
                        rollout status deployment/api-gateway \
                        -n ${K8S_NAMESPACE} --timeout=300s

                    kubectl --kubeconfig="$KUBECONFIG" \
                        rollout status deployment/user-api \
                        -n ${K8S_NAMESPACE} --timeout=300s

                    kubectl --kubeconfig="$KUBECONFIG" \
                        rollout status deployment/notes-api \
                        -n ${K8S_NAMESPACE} --timeout=300s

                    kubectl --kubeconfig="$KUBECONFIG" \
                        rollout status deployment/messaging-api \
                        -n ${K8S_NAMESPACE} --timeout=300s

                    echo "All Fundoo deployments are running!"
                '''
            }
        }
    }

    post {
        success {
            echo 'FundooMicroservice CI/CD completed successfully!'
        }

        failure {
            echo 'Pipeline failed. Check Jenkins Console Output.'
        }

        always {
            echo 'Fundoo CI/CD pipeline execution finished.'
        }
    }
}
